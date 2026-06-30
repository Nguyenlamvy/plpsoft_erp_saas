using Microsoft.EntityFrameworkCore;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Constants;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IFinanceDbContext _context;

    public PaymentService(IFinanceDbContext context)
    {
        _context = context;
    }

    public async Task<long> CreatePaymentAsync(CreatePaymentRequest request)
    {
        bool isInMemory = _context.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory";
        using var transaction = isInMemory ? null : await _context.BeginTransactionAsync();
        try
        {
            // 1. Tạo bản ghi Payment
            var payment = new Payment
            {
                CompanyID = request.CompanyID,
                BranchID = request.BranchID,
                PaymentCode = request.PaymentCode,
                PaymentTypeID = request.PaymentTypeID,
                PaymentMethodID = request.PaymentMethodID,
                CustomerID = request.CustomerID,
                SupplierID = request.SupplierID,
                TotalAmount = request.TotalAmount,
                PaymentDate = request.PaymentDate,
                PaymentStatusID = FinanceConstants.PaymentStatus.Completed,
                CreatedByUserID = request.CreatedByUserID,
                CreatedAt = DateTime.Now,
                Note = request.Note
            };

            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            long partyTypeID = request.CustomerID.HasValue ? FinanceConstants.PartyType.Customer : FinanceConstants.PartyType.Supplier;
            long partyID = request.CustomerID ?? request.SupplierID ?? throw new Exception("Phải có đối tượng Khách hàng hoặc Nhà cung cấp.");

            // 2. Xử lý Cấn trừ Hóa đơn (Invoice Applies)
            decimal remainingPaymentAmount = request.TotalAmount;
            
            if (request.InvoiceApplies != null && request.InvoiceApplies.Any())
            {
                // Phân bổ thủ công
                foreach (var apply in request.InvoiceApplies)
                {
                    await ApplyToInvoice(payment.PaymentID, apply.RefTypeID, apply.RefID, apply.AppliedAmount, request.CreatedByUserID);
                }
            }
            else
            {
                // Phân bổ tự động FIFO
                var invoices = await _context.InvoiceDebts
                    .Where(x => x.CompanyID == request.CompanyID && x.PartyTypeID == partyTypeID && x.PartyID == partyID && x.RemainingAmount > 0)
                    .OrderBy(x => x.DueDate)
                    .ThenBy(x => x.CreatedAt)
                    .ToListAsync();

                foreach (var invoice in invoices)
                {
                    if (remainingPaymentAmount <= 0) break;

                    decimal amountToApply = Math.Min(remainingPaymentAmount, invoice.RemainingAmount);
                    await ApplyToInvoice(payment.PaymentID, invoice.RefTypeID, invoice.RefID, amountToApply, request.CreatedByUserID);
                    remainingPaymentAmount -= amountToApply;
                }
            }

            // 3. Ghi Sổ chi tiết Công nợ (Ledger)
            var lastLedger = await _context.CustomerSupplierLedger
                .Where(x => x.CompanyID == request.CompanyID && x.PartyTypeID == partyTypeID && x.PartyID == partyID)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();
            
            decimal currentBalance = lastLedger?.BalanceAfter ?? 0;
            decimal balanceAfter = currentBalance - request.TotalAmount;

            var ledgerEntry = new CustomerSupplierLedger
            {
                CompanyID = request.CompanyID,
                BranchID = request.BranchID,
                PartyTypeID = partyTypeID,
                PartyID = partyID,
                RefTypeID = FinanceConstants.RefType.Payment,
                RefID = payment.PaymentID,
                TransactionDate = request.PaymentDate,
                IncreaseAmount = 0,
                DecreaseAmount = request.TotalAmount,
                BalanceAfter = balanceAfter,
                Note = request.Note ?? $"Thanh toán theo phiếu {request.PaymentCode}",
                CreatedByUserID = request.CreatedByUserID,
                CreatedAt = DateTime.Now
            };

            _context.CustomerSupplierLedger.Add(ledgerEntry);

            // 4. Cập nhật Snapshot Tổng nợ (PartyDebts)
            var partyDebt = await _context.PartyDebts
                .FirstOrDefaultAsync(x => x.CompanyID == request.CompanyID && x.PartyTypeID == partyTypeID && x.PartyID == partyID);

            if (partyDebt == null)
            {
                partyDebt = new PartyDebt
                {
                    CompanyID = request.CompanyID,
                    PartyTypeID = partyTypeID,
                    PartyID = partyID,
                    TotalInvoiceAmount = request.TotalAmount, // Giả định invoice khớp
                    TotalPaidAmount = request.TotalAmount,
                    TotalDebtAmount = 0,
                    LastCalculatedAt = DateTime.Now
                };
                _context.PartyDebts.Add(partyDebt);
            }
            else
            {
                partyDebt.TotalPaidAmount += request.TotalAmount;
                partyDebt.TotalDebtAmount -= request.TotalAmount;
                partyDebt.LastCalculatedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            if (transaction != null) await transaction.CommitAsync();

            return payment.PaymentID;
        }
        catch (Exception)
        {
            if (transaction != null) await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task CancelPaymentAsync(long paymentId, long cancelledByUserId)
    {
        bool isInMemory = _context.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory";
        using var transaction = isInMemory ? null : await _context.BeginTransactionAsync();
        try
        {
            var payment = await _context.Payments.FindAsync(paymentId);
            if (payment == null || payment.PaymentStatusID == FinanceConstants.PaymentStatus.Canceled)
                return;

            // 1. Đổi trạng thái phiếu sang Canceled
            payment.PaymentStatusID = FinanceConstants.PaymentStatus.Canceled;

            // 2. Hoàn tác cấn trừ trên hóa đơn
            var applies = await _context.PaymentInvoiceApplies
                .Where(x => x.PaymentID == paymentId)
                .ToListAsync();

            foreach (var apply in applies)
            {
                var invoice = await _context.InvoiceDebts.FindAsync(apply.RefTypeID, apply.RefID);
                if (invoice != null)
                {
                    invoice.PaidAmount -= apply.AppliedAmount;
                    invoice.RemainingAmount += apply.AppliedAmount;
                    
                    // Cập nhật lại trạng thái nợ hóa đơn
                    if (invoice.PaidAmount == 0) invoice.DebtStatusID = FinanceConstants.DebtStatus.Open;
                    else invoice.DebtStatusID = FinanceConstants.DebtStatus.Partial;
                    
                    invoice.LastUpdatedAt = DateTime.Now;
                }
            }
            
            // Xóa các dòng phân bổ
            _context.PaymentInvoiceApplies.RemoveRange(applies);

            // 3. Ghi bút toán đảo vào Ledger
            long partyTypeID = payment.CustomerID.HasValue ? FinanceConstants.PartyType.Customer : FinanceConstants.PartyType.Supplier;
            long partyID = payment.CustomerID ?? payment.SupplierID!.Value;

            var lastLedger = await _context.CustomerSupplierLedger
                .Where(x => x.CompanyID == payment.CompanyID && x.PartyTypeID == partyTypeID && x.PartyID == partyID)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();

            var reversalEntry = new CustomerSupplierLedger
            {
                CompanyID = payment.CompanyID,
                BranchID = payment.BranchID,
                PartyTypeID = partyTypeID,
                PartyID = partyID,
                RefTypeID = FinanceConstants.RefType.Payment,
                RefID = payment.PaymentID,
                TransactionDate = DateTime.Now,
                IncreaseAmount = payment.TotalAmount,
                DecreaseAmount = 0,
                BalanceAfter = (lastLedger?.BalanceAfter ?? 0) + payment.TotalAmount,
                Note = $"Hủy phiếu thanh toán {payment.PaymentCode}",
                CreatedByUserID = cancelledByUserId,
                CreatedAt = DateTime.Now
            };
            _context.CustomerSupplierLedger.Add(reversalEntry);

            // 4. Cập nhật lại PartyDebts snapshot
            var partyDebt = await _context.PartyDebts
                .FirstOrDefaultAsync(x => x.CompanyID == payment.CompanyID && x.PartyTypeID == partyTypeID && x.PartyID == partyID);

            if (partyDebt != null)
            {
                partyDebt.TotalPaidAmount -= payment.TotalAmount;
                partyDebt.TotalDebtAmount += payment.TotalAmount;
                partyDebt.LastCalculatedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            if (transaction != null) await transaction.CommitAsync();
        }
        catch (Exception)
        {
            if (transaction != null) await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task ApplyToInvoice(long paymentID, long refTypeID, long refID, decimal amount, long userID)
    {
        var invoice = await _context.InvoiceDebts.FindAsync(refTypeID, refID);
        if (invoice == null) throw new Exception($"Không tìm thấy hóa đơn RefType:{refTypeID}, RefID:{refID}");

        if (amount > invoice.RemainingAmount)
            throw new Exception("Số tiền cấn trừ không được lớn hơn dư nợ còn lại của hóa đơn.");

        // Cập nhật InvoiceDebt
        invoice.PaidAmount += amount;
        invoice.RemainingAmount -= amount;
        
        if (invoice.RemainingAmount == 0) invoice.DebtStatusID = FinanceConstants.DebtStatus.Paid;
        else invoice.DebtStatusID = FinanceConstants.DebtStatus.Partial;
        
        invoice.LastUpdatedAt = DateTime.Now;

        // Thêm dòng Apply
        var apply = new PaymentInvoiceApply
        {
            PaymentID = paymentID,
            RefTypeID = refTypeID,
            RefID = refID,
            AppliedAmount = amount,
            AppliedAt = DateTime.Now,
            CreatedByUserID = userID
        };
        _context.PaymentInvoiceApplies.Add(apply);
    }
}
