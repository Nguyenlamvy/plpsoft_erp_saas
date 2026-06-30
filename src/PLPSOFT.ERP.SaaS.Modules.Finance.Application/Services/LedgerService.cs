using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Constants;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.Services
{
    /// <summary>
    /// Triển khai Sổ chi tiết Công nợ (Append-Only Ledger).
    /// Tuân thủ nguyên tắc: chỉ INSERT, không UPDATE/DELETE trực tiếp.
    /// Hủy giao dịch → sinh Reversal Entry thay vì xóa.
    /// </summary>
    public class LedgerService : ILedgerService
    {
        private readonly IFinanceDbContext _context;
        private readonly ILogger<LedgerService> _logger;

        public LedgerService(IFinanceDbContext context, ILogger<LedgerService> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ─────────────────────────────────────────────────────────────────────
        // READ
        // ─────────────────────────────────────────────────────────────────────

        public async Task<PagedResult<LedgerEntryDto>> GetLedgerEntriesAsync(LedgerFilterDto filter)
        {
            if (filter.PartyID <= 0)
                throw new ArgumentException("PartyID phải lớn hơn 0.", nameof(filter));
            if (filter.PageSize > 500)
                throw new ArgumentException("PageSize không được vượt quá 500.", nameof(filter));
            if (filter.DateFrom.HasValue && filter.DateTo.HasValue && filter.DateFrom > filter.DateTo)
                throw new ArgumentException("DateFrom không được lớn hơn DateTo.", nameof(filter));

            // Join với bảng Payments để lấy PaymentTypeID (Thu/Chi) cho các phiếu thanh toán
            var joinedQuery =
                from ledger in _context.CustomerSupplierLedger
                join payment in _context.Payments
                    on new { ledger.CompanyID, RefID = ledger.RefID }
                    equals new { payment.CompanyID, RefID = payment.PaymentID }
                    into paymentGroup
                from payment in paymentGroup.DefaultIfEmpty()
                where ledger.CompanyID == filter.CompanyID
                   && ledger.PartyTypeID == filter.PartyTypeID
                   && ledger.PartyID == filter.PartyID
                select new { ledger, PaymentTypeID = (long?)payment.PaymentTypeID };

            if (filter.DateFrom.HasValue)
                joinedQuery = joinedQuery.Where(x => x.ledger.TransactionDate >= filter.DateFrom.Value);
            if (filter.DateTo.HasValue)
                joinedQuery = joinedQuery.Where(x => x.ledger.TransactionDate <= filter.DateTo.Value.AddDays(1).AddSeconds(-1));

            // Lọc theo loại phiếu Thu/Chi nếu được chỉ định
            if (filter.PaymentTypeID.HasValue)
                joinedQuery = joinedQuery.Where(x =>
                    x.ledger.RefTypeID == FinanceConstants.RefType.Payment
                    && x.PaymentTypeID == filter.PaymentTypeID.Value);

            var orderedQuery = filter.SortBy?.ToLower() == "createdat"
                ? joinedQuery.OrderBy(x => x.ledger.CreatedAt)
                : joinedQuery.OrderBy(x => x.ledger.TransactionDate).ThenBy(x => x.ledger.LedgerEntryID);

            int totalCount = await orderedQuery.CountAsync();

            var items = await orderedQuery
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            return new PagedResult<LedgerEntryDto>
            {
                Items = items.Select(x => MapToDto(x.ledger, x.PaymentTypeID)).ToList(),
                TotalCount = totalCount,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize
            };
        }

        public async Task<LedgerReportDto> GetLedgerReportAsync(
            long companyId, long partyTypeId, long partyId,
            DateTime dateFrom, DateTime dateTo)
        {
            if (partyId <= 0)
                throw new ArgumentException("PartyID phải lớn hơn 0.");
            if (dateFrom > dateTo)
                throw new ArgumentException("DateFrom không được lớn hơn DateTo.");

            // Dư đầu kỳ: BalanceAfter của entry cuối cùng TRƯỚC dateFrom
            var lastEntryBeforePeriod = await _context.CustomerSupplierLedger
                .Where(x => x.CompanyID == companyId
                         && x.PartyTypeID == partyTypeId
                         && x.PartyID == partyId
                         && x.TransactionDate < dateFrom)
                .OrderByDescending(x => x.TransactionDate)
                .ThenByDescending(x => x.LedgerEntryID)
                .FirstOrDefaultAsync();

            decimal beginningBalance = lastEntryBeforePeriod?.BalanceAfter ?? 0;

            // Các bút toán trong kỳ
            var entries = await _context.CustomerSupplierLedger
                .Where(x => x.CompanyID == companyId
                         && x.PartyTypeID == partyTypeId
                         && x.PartyID == partyId
                         && x.TransactionDate >= dateFrom
                         && x.TransactionDate <= dateTo.AddDays(1).AddSeconds(-1))
                .OrderBy(x => x.TransactionDate)
                .ThenBy(x => x.LedgerEntryID)
                .ToListAsync();

            decimal totalIncrease = entries.Sum(x => x.IncreaseAmount);
            decimal totalDecrease = entries.Sum(x => x.DecreaseAmount);

            return new LedgerReportDto
            {
                CompanyID = companyId,
                PartyTypeID = partyTypeId,
                PartyTypeName = partyTypeId == FinanceConstants.PartyType.Customer ? "Khách hàng" : "Nhà cung cấp",
                PartyID = partyId,
                DateFrom = dateFrom,
                DateTo = dateTo,
                BeginningBalance = beginningBalance,
                TotalIncrease = totalIncrease,
                TotalDecrease = totalDecrease,
                Entries = entries.Select(e => MapToDto(e)).ToList()
            };
        }

        public async Task<LedgerEntryDto?> GetLedgerEntryAsync(long ledgerEntryId)
        {
            var entry = await _context.CustomerSupplierLedger
                .FirstOrDefaultAsync(x => x.LedgerEntryID == ledgerEntryId);
            return entry == null ? null : MapToDto(entry);
        }

        public async Task<BalanceAsOfDto> GetBalanceAsOfAsync(
            long companyId, long partyTypeId, long partyId, DateTime asOfDate)
        {
            if (partyId <= 0)
                throw new ArgumentException("PartyID phải lớn hơn 0.");

            var lastEntry = await _context.CustomerSupplierLedger
                .Where(x => x.CompanyID == companyId
                         && x.PartyTypeID == partyTypeId
                         && x.PartyID == partyId
                         && x.TransactionDate <= asOfDate)
                .OrderByDescending(x => x.TransactionDate)
                .ThenByDescending(x => x.LedgerEntryID)
                .FirstOrDefaultAsync();

            return new BalanceAsOfDto
            {
                CompanyID = companyId,
                PartyTypeID = partyTypeId,
                PartyID = partyId,
                AsOfDate = asOfDate,
                Balance = lastEntry?.BalanceAfter ?? 0
            };
        }

        public async Task<List<LedgerEntryDto>> GetLedgerEntriesByReferenceAsync(long refTypeId, long refId)
        {
            var entries = await _context.CustomerSupplierLedger
                .Where(x => x.RefTypeID == refTypeId && x.RefID == refId)
                .OrderBy(x => x.CreatedAt)
                .ToListAsync();
            return entries.Select(x => MapToDto(x, null)).ToList();
        }

        // ─────────────────────────────────────────────────────────────────────
        // WRITE (nội bộ)
        // ─────────────────────────────────────────────────────────────────────

        public async Task<long> CreateIncreaseEntryAsync(CreateIncreaseEntryCommand cmd)
        {
            ValidateWriteCommand(cmd.CompanyID, cmd.PartyID, cmd.Amount);

            decimal currentBalance = await GetCurrentBalanceAsync(cmd.CompanyID, cmd.PartyTypeID, cmd.PartyID);
            decimal balanceAfter = currentBalance + cmd.Amount;

            var entry = new CustomerSupplierLedger
            {
                CompanyID = cmd.CompanyID,
                BranchID = cmd.BranchID,
                PartyTypeID = cmd.PartyTypeID,
                PartyID = cmd.PartyID,
                RefTypeID = cmd.RefTypeID,
                RefID = cmd.RefID,
                TransactionDate = cmd.TransactionDate,
                IncreaseAmount = cmd.Amount,
                DecreaseAmount = 0,
                BalanceAfter = balanceAfter,
                Note = cmd.Note,
                CreatedByUserID = cmd.CreatedByUserID,
                CreatedAt = DateTime.Now
            };

            _context.CustomerSupplierLedger.Add(entry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Ledger INCREASE entry created: Party={PartyTypeID}/{PartyID}, Amount={Amount}, Balance={Balance}",
                cmd.PartyTypeID, cmd.PartyID, cmd.Amount, balanceAfter);

            return entry.LedgerEntryID;
        }

        public async Task<long> CreateDecreaseEntryAsync(CreateDecreaseEntryCommand cmd)
        {
            ValidateWriteCommand(cmd.CompanyID, cmd.PartyID, cmd.Amount);

            decimal currentBalance = await GetCurrentBalanceAsync(cmd.CompanyID, cmd.PartyTypeID, cmd.PartyID);
            decimal balanceAfter = currentBalance - cmd.Amount;

            if (balanceAfter < 0)
            {
                _logger.LogWarning("Ledger DECREASE sẽ tạo số dư âm: Party={PartyTypeID}/{PartyID}, Balance={Balance}, Amount={Amount}",
                    cmd.PartyTypeID, cmd.PartyID, currentBalance, cmd.Amount);
                // Cho phép âm nếu nghiệp vụ hợp lệ; tuỳ chính sách có thể throw
            }

            var entry = new CustomerSupplierLedger
            {
                CompanyID = cmd.CompanyID,
                BranchID = cmd.BranchID,
                PartyTypeID = cmd.PartyTypeID,
                PartyID = cmd.PartyID,
                RefTypeID = cmd.RefTypeID,
                RefID = cmd.RefID,
                TransactionDate = cmd.TransactionDate,
                IncreaseAmount = 0,
                DecreaseAmount = cmd.Amount,
                BalanceAfter = balanceAfter,
                Note = cmd.Note,
                CreatedByUserID = cmd.CreatedByUserID,
                CreatedAt = DateTime.Now
            };

            _context.CustomerSupplierLedger.Add(entry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Ledger DECREASE entry created: Party={PartyTypeID}/{PartyID}, Amount={Amount}, Balance={Balance}",
                cmd.PartyTypeID, cmd.PartyID, cmd.Amount, balanceAfter);

            return entry.LedgerEntryID;
        }

        public async Task ReverseLedgerEntriesAsync(long refTypeId, long refId, long cancelledByUserId)
        {
            // Tìm tất cả bút toán gốc của chứng từ này (chưa là reversal)
            var originalEntries = await _context.CustomerSupplierLedger
                .Where(x => x.RefTypeID == refTypeId && x.RefID == refId)
                .OrderBy(x => x.LedgerEntryID)
                .ToListAsync();

            if (!originalEntries.Any())
            {
                _logger.LogWarning("Không tìm thấy bút toán để đảo: RefType={RefTypeID}, RefID={RefID}", refTypeId, refId);
                return;
            }

            foreach (var original in originalEntries)
            {
                decimal currentBalance = await GetCurrentBalanceAsync(
                    original.CompanyID, original.PartyTypeID, original.PartyID);

                // Đảo: IncreaseAmount ↔ DecreaseAmount
                decimal reversalIncrease = original.DecreaseAmount;
                decimal reversalDecrease = original.IncreaseAmount;
                decimal balanceAfter = currentBalance + reversalIncrease - reversalDecrease;

                var reversal = new CustomerSupplierLedger
                {
                    CompanyID = original.CompanyID,
                    BranchID = original.BranchID,
                    PartyTypeID = original.PartyTypeID,
                    PartyID = original.PartyID,
                    RefTypeID = refTypeId,
                    RefID = refId,
                    TransactionDate = DateTime.Now,
                    IncreaseAmount = reversalIncrease,
                    DecreaseAmount = reversalDecrease,
                    BalanceAfter = balanceAfter,
                    Note = $"[REVERSAL] Hủy chứng từ RefType:{refTypeId} - RefID:{refId}",
                    CreatedByUserID = cancelledByUserId,
                    CreatedAt = DateTime.Now
                };

                _context.CustomerSupplierLedger.Add(reversal);
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Reversal entries created for RefType={RefTypeID}, RefID={RefID}", refTypeId, refId);
        }

        // ─────────────────────────────────────────────────────────────────────
        // HELPERS
        // ─────────────────────────────────────────────────────────────────────

        private async Task<decimal> GetCurrentBalanceAsync(long companyId, long partyTypeId, long partyId)
        {
            var last = await _context.CustomerSupplierLedger
                .Where(x => x.CompanyID == companyId
                         && x.PartyTypeID == partyTypeId
                         && x.PartyID == partyId)
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.LedgerEntryID)
                .FirstOrDefaultAsync();
            return last?.BalanceAfter ?? 0;
        }

        private static void ValidateWriteCommand(long companyId, long partyId, decimal amount)
        {
            if (companyId <= 0)
                throw new ArgumentException("CompanyID phải lớn hơn 0.");
            if (partyId <= 0)
                throw new ArgumentException("PartyID phải lớn hơn 0.");
            if (amount <= 0)
                throw new ArgumentException("Amount phải lớn hơn 0.");
        }

        private static LedgerEntryDto MapToDto(CustomerSupplierLedger e, long? paymentTypeID = null) => new()
        {
            LedgerEntryID = e.LedgerEntryID,
            CompanyID = e.CompanyID,
            BranchID = e.BranchID,
            PartyTypeID = e.PartyTypeID,
            PartyTypeName = FinanceConstants.PartyType.GetName(e.PartyTypeID),
            PartyID = e.PartyID,
            RefTypeID = e.RefTypeID,
            RefTypeName = FinanceConstants.RefType.GetName(e.RefTypeID),
            RefID = e.RefID,
            TransactionDate = e.TransactionDate,
            IncreaseAmount = e.IncreaseAmount,
            DecreaseAmount = e.DecreaseAmount,
            BalanceAfter = e.BalanceAfter,
            Note = e.Note,
            CreatedByUserID = e.CreatedByUserID,
            CreatedAt = e.CreatedAt,
            PaymentTypeID = paymentTypeID,
            PaymentTypeName = paymentTypeID switch
            {
                1 => "Thu",
                2 => "Chi",
                _ => null
            }
        };
    }
}