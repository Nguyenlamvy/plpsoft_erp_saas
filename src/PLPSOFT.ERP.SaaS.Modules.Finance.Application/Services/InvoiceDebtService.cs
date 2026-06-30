using Microsoft.EntityFrameworkCore;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Constants;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.Services;

public class InvoiceDebtService : IInvoiceDebtService
{
    private readonly IFinanceDbContext _context;

    public InvoiceDebtService(IFinanceDbContext context)
    {
        _context = context;
    }

    public async Task<InvoiceDebtDto> CreateDebtFromInvoiceAsync(CreateDebtRequest request)
    {
        var existing = await _context.InvoiceDebts
            .FirstOrDefaultAsync(x => x.RefTypeID == request.RefTypeID && x.RefID == request.RefID);

        if (existing != null)
        {
            throw new InvalidOperationException($"Debt for invoice type {request.RefTypeID}, id {request.RefID} already exists!");
        }

        var debt = new InvoiceDebt
        {
            RefTypeID = request.RefTypeID,
            RefID = request.RefID,
            CompanyID = request.CompanyID,
            PartyTypeID = request.PartyTypeID,
            PartyID = request.PartyID,
            InvoiceAmount = request.InvoiceAmount,
            PaidAmount = 0,
            RemainingAmount = request.InvoiceAmount,
            DebtStatusID = FinanceConstants.DebtStatus.Open,
            DueDate = request.DueDate.HasValue ? DateOnly.FromDateTime(request.DueDate.Value) : DateOnly.FromDateTime(DateTime.Now.AddDays(30)),
            CreatedAt = DateTime.Now,
            LastUpdatedAt = DateTime.Now
        };

        _context.InvoiceDebts.Add(debt);
        await _context.SaveChangesAsync();

        return MapToDto(debt);
    }

    public async Task UpdateDebtStatusAsync(long refTypeId, long refId)
    {
        var debt = await _context.InvoiceDebts
            .FirstOrDefaultAsync(x => x.RefTypeID == refTypeId && x.RefID == refId);

        if (debt == null)
            throw new KeyNotFoundException($"Debt not found for RefType {refTypeId}, RefID {refId}");

        var newStatusId = CalculateDebtStatus(debt.RemainingAmount, debt.InvoiceAmount);

        if (debt.DebtStatusID != newStatusId)
        {
            debt.DebtStatusID = newStatusId;
            debt.LastUpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();
        }
    }

    public async Task UpdatePaidAmountAsync(long refTypeId, long refId, decimal additionalPaidAmount)
    {
        var debt = await _context.InvoiceDebts
            .FirstOrDefaultAsync(x => x.RefTypeID == refTypeId && x.RefID == refId);

        if (debt == null)
            throw new KeyNotFoundException($"Debt not found for RefType {refTypeId}, RefID {refId}");

        debt.PaidAmount += additionalPaidAmount;
        debt.RemainingAmount = debt.InvoiceAmount - debt.PaidAmount;

        if (debt.RemainingAmount < 0) debt.RemainingAmount = 0;
        if (debt.PaidAmount > debt.InvoiceAmount) debt.PaidAmount = debt.InvoiceAmount;

        debt.LastUpdatedAt = DateTime.Now;
        debt.DebtStatusID = CalculateDebtStatus(debt.RemainingAmount, debt.InvoiceAmount);

        await _context.SaveChangesAsync();
    }

    public async Task<(IEnumerable<InvoiceDebtDto> Items, int TotalCount)> GetPendingDebtsAsync(DebtFilterDto filter)
    {
        var query = _context.InvoiceDebts
            .Where(x => x.RemainingAmount > 0)
            .AsQueryable();

        if (filter.PartyTypeID.HasValue)
            query = query.Where(x => x.PartyTypeID == filter.PartyTypeID.Value);
        if (filter.PartyID.HasValue)
            query = query.Where(x => x.PartyID == filter.PartyID.Value);
        if (!string.IsNullOrEmpty(filter.DebtStatus))
        {
            var statusId = GetStatusIdFromString(filter.DebtStatus);
            if (statusId.HasValue) query = query.Where(x => x.DebtStatusID == statusId.Value);
        }
        if (filter.FromDate.HasValue)
        {
            var fromDate = DateOnly.FromDateTime(filter.FromDate.Value);
            query = query.Where(x => x.DueDate >= fromDate);
        }
        if (filter.ToDate.HasValue)
        {
            var toDate = DateOnly.FromDateTime(filter.ToDate.Value);
            query = query.Where(x => x.DueDate <= toDate);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(x => x.DueDate)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        var result = items.Select(x => MapToDto(x)).ToList();

        foreach (var item in result)
        {
            item.RefTypeName = FinanceConstants.RefType.GetName(item.RefTypeID);
            item.PartyTypeName = FinanceConstants.PartyType.GetName(item.PartyTypeID);
            item.PartyName = item.PartyTypeID == FinanceConstants.PartyType.Customer
                ? $"Khách hàng {item.PartyID}"
                : $"Nhà cung cấp {item.PartyID}";
        }

        return (result, totalCount);
    }

    public async Task<InvoiceDebtDto?> GetDebtDetailAsync(long refTypeId, long refId)
    {
        var debt = await _context.InvoiceDebts
            .FirstOrDefaultAsync(x => x.RefTypeID == refTypeId && x.RefID == refId);

        if (debt == null) return null;
        return MapToDto(debt);
    }

    public async Task<decimal> GetTotalDebtByPartyAsync(long partyTypeId, long partyId)
    {
        return await _context.InvoiceDebts
            .Where(x => x.PartyTypeID == partyTypeId && x.PartyID == partyId && x.RemainingAmount > 0)
            .SumAsync(x => x.RemainingAmount);
    }

    public async Task<IEnumerable<InvoiceDebtDto>> GetUnpaidInvoicesAsync(long companyId, long partyTypeId, long partyId)
    {
        var items = await _context.InvoiceDebts
            .Where(x => x.CompanyID == companyId && x.PartyTypeID == partyTypeId && x.PartyID == partyId && x.RemainingAmount > 0)
            .OrderBy(x => x.DueDate)
            .ToListAsync();

        return items.Select(x => MapToDto(x));
    }

    public bool CanModifyDirectly() => false;

    private long CalculateDebtStatus(decimal remainingAmount, decimal invoiceAmount)
    {
        if (remainingAmount <= 0)
            return FinanceConstants.DebtStatus.Paid;
        if (remainingAmount < invoiceAmount && remainingAmount > 0)
            return FinanceConstants.DebtStatus.Partial;
        return FinanceConstants.DebtStatus.Open;
    }

    private InvoiceDebtDto MapToDto(InvoiceDebt debt)
    {
        return new InvoiceDebtDto
        {
            RefTypeID = debt.RefTypeID,
            RefTypeName = FinanceConstants.RefType.GetName(debt.RefTypeID),
            RefID = debt.RefID,
            CompanyID = debt.CompanyID,
            PartyTypeID = debt.PartyTypeID,
            PartyTypeName = FinanceConstants.PartyType.GetName(debt.PartyTypeID),
            PartyID = debt.PartyID,
            PartyName = debt.PartyTypeID == FinanceConstants.PartyType.Customer
                ? $"Khách hàng {debt.PartyID}"
                : $"Nhà cung cấp {debt.PartyID}",
            InvoiceAmount = debt.InvoiceAmount,
            PaidAmount = debt.PaidAmount,
            RemainingAmount = debt.RemainingAmount,
            DebtStatus = GetStatusStringFromId(debt.DebtStatusID),
            DueDate = debt.DueDate.HasValue ? debt.DueDate.Value.ToDateTime(TimeOnly.MinValue) : null,
            OverdueDays = debt.DueDate.HasValue && debt.DueDate.Value < DateOnly.FromDateTime(DateTime.Now)
                ? (DateOnly.FromDateTime(DateTime.Now).DayNumber - debt.DueDate.Value.DayNumber) : 0,
            CreatedAt = debt.CreatedAt,
            LastUpdatedAt = debt.LastUpdatedAt
        };
    }

    private string GetStatusStringFromId(long statusId)
    {
        // Khớp DebtStatusID thực tế trong DB (SystemTypeValues)
        return statusId switch
        {
            FinanceConstants.DebtStatus.Open => "OPEN",
            FinanceConstants.DebtStatus.Partial => "PARTIAL",
            FinanceConstants.DebtStatus.Paid => "PAID",
            FinanceConstants.DebtStatus.Cancelled => "CANCELLED",
            _ => "OPEN"
        };
    }

    private long? GetStatusIdFromString(string status)
    {
        if (string.IsNullOrEmpty(status)) return null;

        return status.ToUpper() switch
        {
            "OPEN" => FinanceConstants.DebtStatus.Open,
            "PARTIAL" => FinanceConstants.DebtStatus.Partial,
            "PAID" => FinanceConstants.DebtStatus.Paid,
            "CANCELLED" => FinanceConstants.DebtStatus.Cancelled,
            _ => null
        };
    }
}