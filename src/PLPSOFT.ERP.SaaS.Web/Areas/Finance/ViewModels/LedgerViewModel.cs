using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;
using System;
using System.Collections.Generic;

namespace PLPSOFT.ERP.SaaS.Web.Areas.Finance.ViewModels
{
    /// <summary>
    /// ViewModel cho trang Sổ chi tiết Công nợ (Customer / Supplier Ledger).
    /// Chứa toàn bộ dữ liệu cần render: bộ lọc, tóm tắt kỳ, danh sách bút toán phân trang.
    /// </summary>
    public class LedgerViewModel
    {
        // ── Bộ lọc hiện tại ────────────────────────────────────────────────
        public long CompanyID { get; set; } = 1;
        public long PartyTypeID { get; set; }         // 1 = Khách hàng, 2 = Nhà cung cấp
        public long PartyID { get; set; }
        public DateTime DateFrom { get; set; } = DateTime.Today.AddMonths(-1);
        public DateTime DateTo { get; set; } = DateTime.Today;
        public long? PaymentTypeID { get; set; }      // null = tất cả | 1 = Thu | 2 = Chi
        public string SortBy { get; set; } = "TransactionDate";
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;

        // ── Tên đối tượng (hiển thị trên tiêu đề) ─────────────────────────
        public string PartyTypeName => PartyTypeID == 1 ? "Khách hàng" : "Nhà cung cấp";
        public string PartyDisplayName { get; set; } = string.Empty;

        // ── Báo cáo tóm tắt kỳ ─────────────────────────────────────────────
        public decimal BeginningBalance { get; set; }
        public decimal TotalIncrease { get; set; }
        public decimal TotalDecrease { get; set; }
        public decimal EndingBalance => BeginningBalance + TotalIncrease - TotalDecrease;

        // ── Danh sách bút toán phân trang ───────────────────────────────────
        public PagedResult<LedgerEntryDto> Entries { get; set; } = new();

        // ── Tiện ích phân trang ─────────────────────────────────────────────
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < Entries.TotalPages;
        public int TotalPages => Entries.TotalPages;
    }

    /// <summary>
    /// ViewModel cho trang danh sách chọn Đối tượng để xem sổ.
    /// </summary>
    public class LedgerSelectViewModel
    {
        public long CompanyID { get; set; } = 1;
        public long? PartyTypeID { get; set; }          // Lọc loại: 1 KH, 2 NCC, null = tất cả
        public string? Search { get; set; }

        public List<PartyDebtDto> Parties { get; set; } = new();
        public int TotalCount { get; set; }
    }
}

namespace PLPSOFT.ERP.SaaS.Web.Areas.Finance.ViewModels
{
    /// <summary>ViewModel cho trang in bảng kê chi tiết hóa đơn công nợ</summary>
    public class DebtInvoicePrintViewModel
    {
        public long CompanyID { get; set; }
        public long PartyTypeID { get; set; }
        public long PartyID { get; set; }
        public string PartyTypeName => PartyTypeID == 1 ? "Khách hàng" : "Nhà cung cấp";
        public string PartyDisplayName { get; set; } = string.Empty;
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }
        public string DebtStatusFilter { get; set; } = "ALL";
        public List<InvoiceDebtDto> Invoices { get; set; } = new();
        public decimal TotalInvoiceAmount => Invoices.Sum(x => x.InvoiceAmount);
        public decimal TotalPaidAmount => Invoices.Sum(x => x.PaidAmount);
        public decimal TotalRemaining => Invoices.Sum(x => x.RemainingAmount);
    }
}
