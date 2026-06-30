using System;
using System.Collections.Generic;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs
{
    // DTO trả về một dòng sổ chi tiết
    public class LedgerEntryDto
    {
        public long LedgerEntryID { get; set; }
        public long CompanyID { get; set; }
        public long BranchID { get; set; }
        public long PartyTypeID { get; set; }
        public string? PartyTypeName { get; set; }
        public long PartyID { get; set; }
        public long RefTypeID { get; set; }
        public string? RefTypeName { get; set; }
        public long RefID { get; set; }
        public DateTime TransactionDate { get; set; }
        public decimal IncreaseAmount { get; set; }
        public decimal DecreaseAmount { get; set; }
        public decimal BalanceAfter { get; set; }
        public string? Note { get; set; }
        public long CreatedByUserID { get; set; }
        public DateTime CreatedAt { get; set; }
        /// <summary>Loại phiếu: 1 = Thu, 2 = Chi. Null nếu không phải phiếu thanh toán.</summary>
        public long? PaymentTypeID { get; set; }
        /// <summary>Tên loại phiếu: "Thu" hoặc "Chi". Null nếu không phải phiếu thanh toán.</summary>
        public string? PaymentTypeName { get; set; }
    }

    // Bộ lọc sổ chi tiết
    public class LedgerFilterDto
    {
        public long CompanyID { get; set; }
        public long PartyTypeID { get; set; }
        public long PartyID { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        /// <summary>Lọc theo loại phiếu: 1 = Thu, 2 = Chi. Null = không lọc.</summary>
        public long? PaymentTypeID { get; set; }
        public string SortBy { get; set; } = "TransactionDate";
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    // Kết quả phân trang chung
    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
        public bool HasNextPage => PageNumber < TotalPages;
        public bool HasPreviousPage => PageNumber > 1;
    }

    // Báo cáo tóm tắt sổ chi tiết
    public class LedgerReportDto
    {
        public long CompanyID { get; set; }
        public long PartyTypeID { get; set; }
        public string? PartyTypeName { get; set; }
        public long PartyID { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public decimal BeginningBalance { get; set; }
        public decimal TotalIncrease { get; set; }
        public decimal TotalDecrease { get; set; }
        public decimal EndingBalance => BeginningBalance + TotalIncrease - TotalDecrease;
        public List<LedgerEntryDto> Entries { get; set; } = new();
    }

    // Dư nợ tại ngày cụ thể
    public class BalanceAsOfDto
    {
        public long CompanyID { get; set; }
        public long PartyTypeID { get; set; }
        public long PartyID { get; set; }
        public DateTime AsOfDate { get; set; }
        public decimal Balance { get; set; }
    }

    // Command tạo bút toán tăng nợ (nội bộ, gọi từ InvoiceDebtService)
    public class CreateIncreaseEntryCommand
    {
        public long CompanyID { get; set; }
        public long BranchID { get; set; }
        public long PartyTypeID { get; set; }
        public long PartyID { get; set; }
        public long RefTypeID { get; set; }
        public long RefID { get; set; }
        public DateTime TransactionDate { get; set; }
        public decimal Amount { get; set; }
        public string? Note { get; set; }
        public long CreatedByUserID { get; set; }
    }

    // Command tạo bút toán giảm nợ (nội bộ, gọi từ PaymentService)
    public class CreateDecreaseEntryCommand
    {
        public long CompanyID { get; set; }
        public long BranchID { get; set; }
        public long PartyTypeID { get; set; }
        public long PartyID { get; set; }
        public long RefTypeID { get; set; }
        public long RefID { get; set; }
        public DateTime TransactionDate { get; set; }
        public decimal Amount { get; set; }
        public string? Note { get; set; }
        public long CreatedByUserID { get; set; }
    }
}