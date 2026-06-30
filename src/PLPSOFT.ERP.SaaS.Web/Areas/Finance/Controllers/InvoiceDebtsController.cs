using Microsoft.AspNetCore.Mvc;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;
using PLPSOFT.ERP.SaaS.Web.Areas.Finance.ViewModels;

namespace PLPSOFT.ERP.SaaS.Web.Areas.Finance.Controllers;

[Area("Finance")]
public class InvoiceDebtsController : Controller
{
    private readonly IInvoiceDebtService _invoiceDebtService;
    private readonly IDebtService _debtService;

    public InvoiceDebtsController(IInvoiceDebtService invoiceDebtService, IDebtService debtService)
    {
        _invoiceDebtService = invoiceDebtService;
        _debtService = debtService;
    }

    public async Task<IActionResult> Index(string partyType = "ALL", long companyId = 1)
    {
        var agingResult = await _debtService.GetAgingReportAsync(companyId, partyType);

        var viewModel = new DebtReportViewModel
        {
            CompanyID = companyId,
            PartyTypeFilter = partyType,
            PartyDebts = await _debtService.GetPartyDebtSummaryAsync(companyId, partyType),
            AgingReport = agingResult.Rows
        };

        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> RefreshDebts(long companyId = 1)
    {
        await _debtService.RecalculateAllPartyDebtsAsync(companyId);
        return RedirectToAction(nameof(Index), new { companyId });
    }

    public async Task<IActionResult> Details(long refTypeId, long refId)
    {
        var debt = await _invoiceDebtService.GetDebtDetailAsync(refTypeId, refId);
        if (debt == null) return NotFound();
        return View(debt);
    }

    [HttpGet]
    public async Task<IActionResult> GetUnpaidInvoices(long partyTypeId, long partyId, long companyId = 1)
    {
        var invoices = await _invoiceDebtService.GetUnpaidInvoicesAsync(companyId, partyTypeId, partyId);
        return Json(invoices);
    }
}
