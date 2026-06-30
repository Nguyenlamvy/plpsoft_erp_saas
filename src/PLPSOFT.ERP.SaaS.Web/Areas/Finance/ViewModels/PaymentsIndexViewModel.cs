using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;
using System;
using System.Collections.Generic;

namespace PLPSOFT.ERP.SaaS.Web.Areas.Finance.ViewModels
{
    /// <summary>
    /// ViewModel cho trang Sổ Quỹ, hỗ trợ tách riêng biệt và lọc độc lập
    /// giữa Phiếu Thu (Receipts) và Phiếu Chi (Disbursements).
    /// </summary>
    public class PaymentsIndexViewModel
    {
        // ── Phiếu thu (Receipts - PaymentTypeID = 1) ──
        public List<Payment> Receipts { get; set; } = new();
        public DateTime? ThuFromDate { get; set; }
        public DateTime? ThuToDate { get; set; }
        public string? ThuSearch { get; set; }

        // ── Phiếu chi (Disbursements - PaymentTypeID = 2) ──
        public List<Payment> Disbursements { get; set; } = new();
        public DateTime? ChiFromDate { get; set; }
        public DateTime? ChiToDate { get; set; }
        public string? ChiSearch { get; set; }

        // Tab đang hoạt động: "thu" hoặc "chi"
        public string ActiveTab { get; set; } = "thu";
    }
}
