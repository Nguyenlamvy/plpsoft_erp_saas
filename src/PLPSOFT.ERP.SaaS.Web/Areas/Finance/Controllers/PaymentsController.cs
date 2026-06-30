using Microsoft.AspNetCore.Mvc;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;
using PLPSOFT.ERP.SaaS.Web.Areas.Finance.ViewModels;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace PLPSOFT.ERP.SaaS.Web.Areas.Finance.Controllers;

[Area("Finance")]
public class PaymentsController : Controller
{
    private readonly IPaymentService _paymentService;
    private readonly IFinanceDbContext _context;

    public PaymentsController(IPaymentService paymentService, IFinanceDbContext context)
    {
        _paymentService = paymentService;
        _context = context;
    }

    public async Task<IActionResult> Index(
        DateTime? thuFromDate, DateTime? thuToDate, string? thuSearch,
        DateTime? chiFromDate, DateTime? chiToDate, string? chiSearch,
        string activeTab = "thu")
    {
        // 1. Lọc và lấy danh sách Phiếu Thu (PaymentTypeID = 1)
        var queryReceipts = _context.Payments.Where(x => x.PaymentTypeID == 1);
        if (thuFromDate.HasValue) queryReceipts = queryReceipts.Where(x => x.PaymentDate >= thuFromDate.Value);
        if (thuToDate.HasValue) queryReceipts = queryReceipts.Where(x => x.PaymentDate <= thuToDate.Value);
        if (!string.IsNullOrEmpty(thuSearch))
        {
            queryReceipts = queryReceipts.Where(x => x.PaymentCode.Contains(thuSearch)
                || x.CustomerID.ToString() == thuSearch
                || x.SupplierID.ToString() == thuSearch);
        }
        var receipts = await queryReceipts
            .OrderByDescending(x => x.CreatedAt)
            .Take(100)
            .ToListAsync();

        // 2. Lọc và lấy danh sách Phiếu Chi (PaymentTypeID = 2)
        var queryDisbursements = _context.Payments.Where(x => x.PaymentTypeID == 2);
        if (chiFromDate.HasValue) queryDisbursements = queryDisbursements.Where(x => x.PaymentDate >= chiFromDate.Value);
        if (chiToDate.HasValue) queryDisbursements = queryDisbursements.Where(x => x.PaymentDate <= chiToDate.Value);
        if (!string.IsNullOrEmpty(chiSearch))
        {
            queryDisbursements = queryDisbursements.Where(x => x.PaymentCode.Contains(chiSearch)
                || x.CustomerID.ToString() == chiSearch
                || x.SupplierID.ToString() == chiSearch);
        }
        var disbursements = await queryDisbursements
            .OrderByDescending(x => x.CreatedAt)
            .Take(100)
            .ToListAsync();

        var vm = new PaymentsIndexViewModel
        {
            Receipts = receipts,
            ThuFromDate = thuFromDate,
            ThuToDate = thuToDate,
            ThuSearch = thuSearch,

            Disbursements = disbursements,
            ChiFromDate = chiFromDate,
            ChiToDate = chiToDate,
            ChiSearch = chiSearch,

            ActiveTab = activeTab
        };

        return View(vm);
    }

    public IActionResult Create()
    {
        return View(new CreatePaymentRequest());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreatePaymentRequest request)
    {
        if (request.CompanyID == 0) request.CompanyID = 1;

        // Luôn tự sinh PaymentCode — người dùng không được nhập tay
        request.PaymentCode = await GeneratePaymentCodeAsync(request.CompanyID, request.PaymentTypeID);

        // Xóa lỗi validation của PaymentCode (nếu có) vì field là readonly
        ModelState.Remove(nameof(request.PaymentCode));

        if (ModelState.IsValid)
        {
            await _paymentService.CreatePaymentAsync(request);
            return RedirectToAction(nameof(Index), new { activeTab = request.PaymentTypeID == 2 ? "chi" : "thu" });
        }
        return View(request);
    }

    public async Task<IActionResult> Print(long id)
    {
        var payment = await _context.Payments
            .FirstOrDefaultAsync(x => x.PaymentID == id);

        if (payment == null) return NotFound();

        return View(payment);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(long id, string? activeTab)
    {
        long currentUserId = 1;
        await _paymentService.CancelPaymentAsync(id, currentUserId);
        return RedirectToAction(nameof(Index), new { activeTab = activeTab ?? "thu" });
    }

    // ─── HELPER ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Sinh mã phiếu tự động: PT (Thu) hoặc PC (Chi) + YYYYMM + số thứ tự 4 chữ số.
    /// Ví dụ: PT202506001, PC202506002
    /// </summary>
    private async Task<string> GeneratePaymentCodeAsync(long companyId, long paymentTypeId)
    {
        // PaymentTypeID: 1 = Thu, 2 = Chi
        string prefix = paymentTypeId == 1 ? "PT" : "PC";
        string yearMonth = DateTime.Now.ToString("yyyyMM");
        string pattern = $"{prefix}{yearMonth}";

        // Lấy số thứ tự lớn nhất hiện tại trong tháng này
        var lastCode = await _context.Payments
            .Where(x => x.CompanyID == companyId && x.PaymentCode.StartsWith(pattern))
            .OrderByDescending(x => x.PaymentCode)
            .Select(x => x.PaymentCode)
            .FirstOrDefaultAsync();

        int nextSeq = 1;
        if (lastCode != null && lastCode.Length > pattern.Length)
        {
            string seqPart = lastCode.Substring(pattern.Length);
            if (int.TryParse(seqPart, out int lastSeq))
                nextSeq = lastSeq + 1;
        }

        return $"{pattern}{nextSeq:D3}";
    }
}
