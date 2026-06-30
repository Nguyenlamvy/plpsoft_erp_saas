using Microsoft.EntityFrameworkCore;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Constants;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.Services
{
    /// <summary>
    /// Quản lý Snapshot tổng nợ (PartyDebts) và Báo cáo Tuổi nợ (Aging Report).
    /// Snapshot được cập nhật tự động qua UpsertPartyDebtAsync — người dùng không CRUD trực tiếp.
    /// </summary>
    public class PartyDebtService : IPartyDebtService
    {
        private readonly IFinanceDbContext _context;

        public PartyDebtService(IFinanceDbContext context)
        {
            _context = context;
        }

        // ─── READ ──────────────────────────────────────────────────────────────

        public async Task<PartyDebtDto?> GetPartyDebtAsync(long companyId, long partyTypeId, long partyId)
        {
            var entity = await _context.PartyDebts
                .FirstOrDefaultAsync(x => x.CompanyID == companyId
                                       && x.PartyTypeID == partyTypeId
                                       && x.PartyID == partyId);

            return entity == null ? null : MapToDto(entity);
        }

        public async Task<PagedResult<PartyDebtDto>> GetPartyDebtsAsync(PartyDebtFilterDto filter)
        {
            var query = _context.PartyDebts
                .Where(x => x.CompanyID == filter.CompanyID)
                .AsQueryable();

            if (filter.PartyTypeID.HasValue)
                query = query.Where(x => x.PartyTypeID == filter.PartyTypeID.Value);
            if (filter.PartyID.HasValue)
                query = query.Where(x => x.PartyID == filter.PartyID.Value);
            if (filter.OnlyWithDebt)
                query = query.Where(x => x.TotalDebtAmount > 0);

            int totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.TotalDebtAmount)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            return new PagedResult<PartyDebtDto>
            {
                Items = items.Select(MapToDto).ToList(),
                TotalCount = totalCount,
                PageNumber = filter.Page,
                PageSize = filter.PageSize
            };
        }

        // ─── WRITE (nội bộ — gọi từ InvoiceDebtService & PaymentService) ──────

        public async Task UpsertPartyDebtAsync(
            long companyId, long partyTypeId, long partyId,
            decimal deltaInvoice, decimal deltaPaid)
        {
            var entity = await _context.PartyDebts
                .FirstOrDefaultAsync(x => x.CompanyID == companyId
                                       && x.PartyTypeID == partyTypeId
                                       && x.PartyID == partyId);

            if (entity == null)
            {
                entity = new PartyDebt
                {
                    CompanyID = companyId,
                    PartyTypeID = partyTypeId,
                    PartyID = partyId,
                    TotalInvoiceAmount = Math.Max(0, deltaInvoice),
                    TotalPaidAmount = Math.Max(0, deltaPaid),
                    TotalDebtAmount = Math.Max(0, deltaInvoice - deltaPaid),
                    LastCalculatedAt = DateTime.Now
                };
                _context.PartyDebts.Add(entity);
            }
            else
            {
                entity.TotalInvoiceAmount += deltaInvoice;
                entity.TotalPaidAmount += deltaPaid;
                entity.TotalDebtAmount = Math.Max(0, entity.TotalInvoiceAmount - entity.TotalPaidAmount);
                entity.LastCalculatedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();
        }

        // ─── AGING REPORT ──────────────────────────────────────────────────────

        public async Task<AgingReportDto> GetAgingReportAsync(AgingFilterDto filter)
        {
            var asOf = filter.AsOfDate ?? DateTime.Today;
            var asOfDate = DateOnly.FromDateTime(asOf);

            var query = _context.InvoiceDebts
                .Where(x => x.CompanyID == filter.CompanyID && x.RemainingAmount > 0);

            if (filter.PartyTypeID.HasValue)
                query = query.Where(x => x.PartyTypeID == filter.PartyTypeID.Value);
            if (filter.PartyID.HasValue)
                query = query.Where(x => x.PartyID == filter.PartyID.Value);

            var debts = await query.ToListAsync();

            var rows = debts
                .GroupBy(x => new { x.PartyTypeID, x.PartyID })
                .Select(g => new AgingReportRowDto
                {
                    PartyTypeID = g.Key.PartyTypeID,
                    PartyTypeName = g.Key.PartyTypeID == FinanceConstants.PartyType.Customer
                        ? "Khách hàng" : "Nhà cung cấp",
                    PartyID = g.Key.PartyID,
                    PartyName = g.Key.PartyTypeID == FinanceConstants.PartyType.Customer
                        ? $"Khách hàng #{g.Key.PartyID}" : $"Nhà cung cấp #{g.Key.PartyID}",
                    TotalRemaining = g.Sum(x => x.RemainingAmount),
                    Current = g.Where(x => !x.DueDate.HasValue || x.DueDate >= asOfDate)
                               .Sum(x => x.RemainingAmount),
                    Overdue1To30 = g.Where(x => x.DueDate.HasValue
                                             && x.DueDate < asOfDate
                                             && x.DueDate >= asOfDate.AddDays(-30))
                                   .Sum(x => x.RemainingAmount),
                    Overdue31To60 = g.Where(x => x.DueDate.HasValue
                                              && x.DueDate < asOfDate.AddDays(-30)
                                              && x.DueDate >= asOfDate.AddDays(-60))
                                    .Sum(x => x.RemainingAmount),
                    Overdue61To90 = g.Where(x => x.DueDate.HasValue
                                              && x.DueDate < asOfDate.AddDays(-60)
                                              && x.DueDate >= asOfDate.AddDays(-90))
                                    .Sum(x => x.RemainingAmount),
                    OverdueOver90 = g.Where(x => x.DueDate.HasValue && x.DueDate < asOfDate.AddDays(-90))
                                    .Sum(x => x.RemainingAmount)
                })
                .OrderByDescending(r => r.TotalRemaining)
                .ToList();

            return new AgingReportDto
            {
                CompanyID = filter.CompanyID,
                PartyTypeID = filter.PartyTypeID,
                AsOfDate = asOf,
                Rows = rows
            };
        }

        // ─── HELPERS ───────────────────────────────────────────────────────────

        private static PartyDebtDto MapToDto(PartyDebt x) => new()
        {
            CompanyID = x.CompanyID,
            PartyTypeID = x.PartyTypeID,
            PartyTypeName = x.PartyTypeID == FinanceConstants.PartyType.Customer
                ? "Khách hàng" : "Nhà cung cấp",
            PartyID = x.PartyID,
            PartyName = x.PartyTypeID == FinanceConstants.PartyType.Customer
                ? $"Khách hàng #{x.PartyID}" : $"Nhà cung cấp #{x.PartyID}",
            TotalInvoiceAmount = x.TotalInvoiceAmount,
            TotalPaidAmount = x.TotalPaidAmount,
            TotalDebtAmount = x.TotalDebtAmount,
            LastCalculatedAt = x.LastCalculatedAt
        };
    }
}
