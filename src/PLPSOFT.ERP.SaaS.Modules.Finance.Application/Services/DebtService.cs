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

public class DebtService : IDebtService
{
    private readonly IFinanceDbContext _context;

    public DebtService(IFinanceDbContext context)
    {
        _context = context;
    }

    public async Task<List<PartyDebtDto>> GetPartyDebtSummaryAsync(long companyId, string partyTypeFilter)
    {
        var query = _context.PartyDebts
            .Where(x => x.CompanyID == companyId);

        if (!string.IsNullOrEmpty(partyTypeFilter) && partyTypeFilter.ToUpper() != "ALL")
        {
            long partyTypeId = partyTypeFilter.ToUpper() == "CUSTOMER" ? 1 : 2;
            query = query.Where(x => x.PartyTypeID == partyTypeId);
        }

        var data = await query.ToListAsync();

        return data.Select(x => new PartyDebtDto
        {
            CompanyID = x.CompanyID,
            PartyTypeID = x.PartyTypeID,
            PartyTypeName = FinanceConstants.PartyType.GetName(x.PartyTypeID),
            PartyID = x.PartyID,
            PartyName = x.PartyTypeID == FinanceConstants.PartyType.Customer
                ? $"Khách hàng {x.PartyID}" : $"Nhà cung cấp {x.PartyID}",
            TotalInvoiceAmount = x.TotalInvoiceAmount,
            TotalPaidAmount = x.TotalPaidAmount,
            TotalDebtAmount = x.TotalDebtAmount,
            LastCalculatedAt = x.LastCalculatedAt
        }).ToList();
    }

    public async Task<AgingReportDto> GetAgingReportAsync(long companyId, string partyTypeFilter)
    {
        var today = DateTime.Today;
        long? partyTypeId = null;

        if (!string.IsNullOrEmpty(partyTypeFilter) && partyTypeFilter.ToUpper() != "ALL")
            partyTypeId = partyTypeFilter.ToUpper() == "CUSTOMER" ? 1 : 2;

        var query = _context.InvoiceDebts
            .Where(x => x.CompanyID == companyId && x.RemainingAmount > 0);

        if (partyTypeId.HasValue)
            query = query.Where(x => x.PartyTypeID == partyTypeId.Value);

        var debts = await query.ToListAsync();

        var rows = debts
            .GroupBy(x => new { x.PartyID, x.PartyTypeID })
            .Select(g =>
            {
                var todayOnly = DateOnly.FromDateTime(today);
                return new AgingReportRowDto
                {
                    PartyTypeID = g.Key.PartyTypeID,
                    PartyTypeName = g.Key.PartyTypeID == 1 ? "Khách hàng" : "Nhà cung cấp",
                    PartyID = g.Key.PartyID,
                    PartyName = g.Key.PartyTypeID == 1
                        ? $"Khách hàng {g.Key.PartyID}"
                        : $"Nhà cung cấp {g.Key.PartyID}",
                    TotalRemaining = g.Sum(x => x.RemainingAmount),
                    // Không có DueDate → xếp vào Current (trong hạn)
                    Current = g.Where(x => !x.DueDate.HasValue || x.DueDate >= todayOnly).Sum(x => x.RemainingAmount),
                    Overdue1To30 = g.Where(x => x.DueDate.HasValue && x.DueDate < todayOnly && x.DueDate >= todayOnly.AddDays(-30)).Sum(x => x.RemainingAmount),
                    Overdue31To60 = g.Where(x => x.DueDate.HasValue && x.DueDate < todayOnly.AddDays(-30) && x.DueDate >= todayOnly.AddDays(-60)).Sum(x => x.RemainingAmount),
                    Overdue61To90 = g.Where(x => x.DueDate.HasValue && x.DueDate < todayOnly.AddDays(-60) && x.DueDate >= todayOnly.AddDays(-90)).Sum(x => x.RemainingAmount),
                    OverdueOver90 = g.Where(x => x.DueDate.HasValue && x.DueDate < todayOnly.AddDays(-90)).Sum(x => x.RemainingAmount)
                };
            })
            .ToList();

        return new AgingReportDto
        {
            CompanyID = companyId,
            PartyTypeID = partyTypeId,
            AsOfDate = today,
            Rows = rows
        };
    }

    public async Task RecalculateAllPartyDebtsAsync(long companyId)
    {
        var allDebts = await _context.InvoiceDebts
            .Where(x => x.CompanyID == companyId)
            .GroupBy(x => new { x.PartyTypeID, x.PartyID })
            .Select(g => new
            {
                g.Key.PartyTypeID,
                g.Key.PartyID,
                TotalInvoice = g.Sum(x => x.InvoiceAmount),
                TotalPaid = g.Sum(x => x.PaidAmount),
                TotalDebt = g.Sum(x => x.RemainingAmount)
            })
            .ToListAsync();

        foreach (var item in allDebts)
        {
            var partyDebt = await _context.PartyDebts
                .FirstOrDefaultAsync(x => x.CompanyID == companyId
                                       && x.PartyTypeID == item.PartyTypeID
                                       && x.PartyID == item.PartyID);

            if (partyDebt == null)
            {
                partyDebt = new PartyDebt
                {
                    CompanyID = companyId,
                    PartyTypeID = item.PartyTypeID,
                    PartyID = item.PartyID,
                    TotalInvoiceAmount = item.TotalInvoice,
                    TotalPaidAmount = item.TotalPaid,
                    TotalDebtAmount = item.TotalDebt,
                    LastCalculatedAt = DateTime.Now
                };
                _context.PartyDebts.Add(partyDebt);
            }
            else
            {
                partyDebt.TotalInvoiceAmount = item.TotalInvoice;
                partyDebt.TotalPaidAmount = item.TotalPaid;
                partyDebt.TotalDebtAmount = item.TotalDebt;
                partyDebt.LastCalculatedAt = DateTime.Now;
            }
        }

        await _context.SaveChangesAsync();
    }
}