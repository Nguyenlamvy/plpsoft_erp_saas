using System;
using System.Collections.Generic;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs
{
    // Tổng nợ của một đối tượng (realtime snapshot)
    public class PartyDebtDto
    {
        public long CompanyID { get; set; }
        public long PartyTypeID { get; set; }
        public string? PartyTypeName { get; set; }
        public long PartyID { get; set; }
        public string? PartyName { get; set; }
        public decimal TotalInvoiceAmount { get; set; }
        public decimal TotalPaidAmount { get; set; }
        public decimal TotalDebtAmount { get; set; }
        public DateTime LastCalculatedAt { get; set; }
    }

    // Bộ lọc báo cáo tổng hợp công nợ
    public class PartyDebtFilterDto
    {
        public long CompanyID { get; set; }
        public long? PartyTypeID { get; set; }
        public long? PartyID { get; set; }
        public bool OnlyWithDebt { get; set; } = true;
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    // Báo cáo tuổi nợ (Aging) cho một đối tượng
    public class AgingReportRowDto
    {
        public long PartyTypeID { get; set; }
        public string? PartyTypeName { get; set; }
        public long PartyID { get; set; }
        public string? PartyName { get; set; }

        /// <summary>Tổng dư nợ còn lại</summary>
        public decimal TotalRemaining { get; set; }

        /// <summary>Trong hạn (DueDate >= Today)</summary>
        public decimal Current { get; set; }

        /// <summary>Quá hạn 1-30 ngày</summary>
        public decimal Overdue1To30 { get; set; }

        /// <summary>Quá hạn 31-60 ngày</summary>
        public decimal Overdue31To60 { get; set; }

        /// <summary>Quá hạn 61-90 ngày</summary>
        public decimal Overdue61To90 { get; set; }

        /// <summary>Quá hạn trên 90 ngày</summary>
        public decimal OverdueOver90 { get; set; }
    }

    // Kết quả báo cáo tuổi nợ toàn bộ
    public class AgingReportDto
    {
        public long CompanyID { get; set; }
        public long? PartyTypeID { get; set; }
        public DateTime AsOfDate { get; set; }
        public List<AgingReportRowDto> Rows { get; set; } = new();

        // Tổng cộng
        public decimal GrandTotal => SumRows(r => r.TotalRemaining);
        public decimal TotalCurrent => SumRows(r => r.Current);
        public decimal TotalOverdue1To30 => SumRows(r => r.Overdue1To30);
        public decimal TotalOverdue31To60 => SumRows(r => r.Overdue31To60);
        public decimal TotalOverdue61To90 => SumRows(r => r.Overdue61To90);
        public decimal TotalOverdueOver90 => SumRows(r => r.OverdueOver90);

        private decimal SumRows(Func<AgingReportRowDto, decimal> selector)
        {
            decimal sum = 0;
            foreach (var r in Rows) sum += selector(r);
            return sum;
        }
    }

    // Bộ lọc Aging
    public class AgingFilterDto
    {
        public long CompanyID { get; set; }
        public long? PartyTypeID { get; set; }
        public long? PartyID { get; set; }
        public DateTime? AsOfDate { get; set; }
    }
}