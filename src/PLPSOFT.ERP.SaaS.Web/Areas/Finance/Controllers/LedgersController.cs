using Microsoft.AspNetCore.Mvc;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;
using PLPSOFT.ERP.SaaS.Web.Areas.Finance.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace PLPSOFT.ERP.SaaS.Web.Areas.Finance.Controllers;

/// <summary>
/// Sổ chi tiết Công nợ — CHỈ READ.
/// </summary>
[Area("Finance")]
public class LedgersController : Controller
{
    private readonly ILedgerService _ledgerService;
    private readonly IPartyDebtService _partyDebtService;
    private readonly IInvoiceDebtService _invoiceDebtService;

    public LedgersController(
        ILedgerService ledgerService,
        IPartyDebtService partyDebtService,
        IInvoiceDebtService invoiceDebtService)
    {
        _ledgerService = ledgerService;
        _partyDebtService = partyDebtService;
        _invoiceDebtService = invoiceDebtService;
    }

    // ── GET /Finance/Ledgers ──────────────────────────────────────────────────
    // Trang chọn đối tượng — lọc theo Khách hàng / Nhà cung cấp và giữ filter cố định
    public async Task<IActionResult> Index(
        long companyId = 1,
        long? partyTypeId = null,
        string? search = null,
        int page = 1)
    {
        var filter = new PartyDebtFilterDto
        {
            CompanyID = companyId,
            PartyTypeID = partyTypeId,
            OnlyWithDebt = false,
            Page = page,
            PageSize = 50
        };

        var result = await _partyDebtService.GetPartyDebtsAsync(filter);

        // Nếu search, lọc thêm theo tên
        var parties = result.Items;
        if (!string.IsNullOrWhiteSpace(search))
            parties = parties
                .Where(p => p.PartyName != null &&
                            p.PartyName.Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();

        var vm = new LedgerSelectViewModel
        {
            CompanyID = companyId,
            PartyTypeID = partyTypeId,
            Search = search,
            Parties = parties,
            TotalCount = parties.Count
        };

        return View(vm);
    }

    // ── GET /Finance/Ledgers/Detail ───────────────────────────────────────────
    // Bảng kê chi tiết công nợ một đối tượng (hình 1 & 4)
    public async Task<IActionResult> Detail(
        long companyId = 1,
        long partyTypeId = 1,
        long partyId = 0,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        long? paymentTypeId = null,
        string sortBy = "TransactionDate",
        int pageNumber = 1,
        int pageSize = 20)
    {
        if (partyId <= 0) return BadRequest("Vui lòng chọn đối tượng hợp lệ.");

        var from = dateFrom ?? DateTime.Today.AddMonths(-1);
        var to = dateTo ?? DateTime.Today;

        var vm = await BuildLedgerViewModelAsync(
            companyId, partyTypeId, partyId,
            from, to, paymentTypeId, sortBy, pageNumber, pageSize);

        return View(vm);
    }

    // ── GET /Finance/Ledgers/PrintLedger ─────────────────────────────────────
    // In bảng kê chi tiết sổ công nợ (cột Nợ cũ / Phát sinh / Trả / Nợ mới)
    public async Task<IActionResult> PrintLedger(
        long companyId = 1,
        long partyTypeId = 1,
        long partyId = 0,
        DateTime? dateFrom = null,
        DateTime? dateTo = null)
    {
        if (partyId <= 0) return BadRequest("Vui lòng chọn đối tượng.");

        var from = dateFrom ?? new DateTime(DateTime.Today.Year, 1, 1);
        var to = dateTo ?? DateTime.Today;

        var vm = await BuildLedgerViewModelAsync(
            companyId, partyTypeId, partyId,
            from, to, null, "TransactionDate", 1, 500);

        return View(vm);
    }

    // ── GET /Finance/Ledgers/PrintInvoices ────────────────────────────────────
    // In bảng kê chi tiết HÓA ĐƠN công nợ — lấy TẤT CẢ hóa đơn còn nợ, không lọc theo ngày
    public async Task<IActionResult> PrintInvoices(
        long companyId = 1,
        long partyTypeId = 1,
        long partyId = 0,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        string debtStatus = "ALL")
    {
        if (partyId <= 0) return BadRequest("Vui lòng chọn đối tượng.");

        // Dùng GetUnpaidInvoicesAsync — chỉ lọc RemainingAmount > 0, không lọc DueDate
        // GetPendingDebtsAsync lọc theo DueDate nên loại hóa đơn chưa đến hạn
        var invoices = await _invoiceDebtService.GetUnpaidInvoicesAsync(companyId, partyTypeId, partyId);

        var list = invoices.ToList();
        if (debtStatus == "OPEN")
            list = list.Where(x => x.DebtStatus == "OPEN").ToList();
        else if (debtStatus == "PARTIAL")
            list = list.Where(x => x.DebtStatus == "PARTIAL").ToList();

        var partyDebt = await _partyDebtService.GetPartyDebtAsync(companyId, partyTypeId, partyId);
        string displayName = partyDebt?.PartyName
            ?? (partyTypeId == 1 ? $"Khách hàng #{partyId}" : $"Nhà cung cấp #{partyId}");

        var vm = new DebtInvoicePrintViewModel
        {
            CompanyID = companyId,
            PartyTypeID = partyTypeId,
            PartyID = partyId,
            PartyDisplayName = displayName,
            DateFrom = dateFrom ?? DateTime.MinValue,
            DateTo = dateTo ?? DateTime.Today,
            DebtStatusFilter = debtStatus,
            Invoices = list
        };

        return View(vm);
    }

    // ── JSON APIs ─────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> BalanceAsOf(
        long companyId, long partyTypeId, long partyId, DateTime asOfDate)
    {
        if (partyId <= 0) return BadRequest();
        var result = await _ledgerService.GetBalanceAsOfAsync(companyId, partyTypeId, partyId, asOfDate);
        return Json(result);
    }

    [HttpGet]
    public async Task<IActionResult> EntriesByRef(long refTypeId, long refId)
    {
        var entries = await _ledgerService.GetLedgerEntriesByReferenceAsync(refTypeId, refId);
        return Json(entries);
    }

    // ── HELPER ────────────────────────────────────────────────────────────────
    private async Task<LedgerViewModel> BuildLedgerViewModelAsync(
        long companyId, long partyTypeId, long partyId,
        DateTime from, DateTime to,
        long? paymentTypeId, string sortBy, int pageNumber, int pageSize)
    {
        var report = await _ledgerService.GetLedgerReportAsync(
            companyId, partyTypeId, partyId, from, to);

        var pagedEntries = await _ledgerService.GetLedgerEntriesAsync(new LedgerFilterDto
        {
            CompanyID = companyId,
            PartyTypeID = partyTypeId,
            PartyID = partyId,
            DateFrom = from,
            DateTo = to,
            PaymentTypeID = paymentTypeId,
            SortBy = sortBy,
            PageNumber = pageNumber,
            PageSize = pageSize
        });

        var partyDebt = await _partyDebtService.GetPartyDebtAsync(companyId, partyTypeId, partyId);
        string displayName = partyDebt?.PartyName
            ?? (partyTypeId == 1 ? $"Khách hàng #{partyId}" : $"Nhà cung cấp #{partyId}");

        return new LedgerViewModel
        {
            CompanyID = companyId,
            PartyTypeID = partyTypeId,
            PartyID = partyId,
            PartyDisplayName = displayName,
            DateFrom = from,
            DateTo = to,
            PaymentTypeID = paymentTypeId,
            SortBy = sortBy,
            PageNumber = pageNumber,
            PageSize = pageSize,
            BeginningBalance = report.BeginningBalance,
            TotalIncrease = report.TotalIncrease,
            TotalDecrease = report.TotalDecrease,
            Entries = pagedEntries
        };
    }
}