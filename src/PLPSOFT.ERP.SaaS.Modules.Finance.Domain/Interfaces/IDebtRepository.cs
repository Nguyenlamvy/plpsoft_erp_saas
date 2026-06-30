namespace PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Interfaces;

public interface IDebtRepository
{
    Task<List<PartyDebtSummary>> GetPartyDebtSummaryAsync(long companyId, string partyTypeFilter);
    Task<List<AgingRow>> GetAgingReportAsync(long companyId, string partyTypeFilter);
    Task RecalculateAllPartyDebtsAsync(long companyId);
}

public class PartyDebtSummary
{
    public long PartyID { get; set; }
    public long PartyTypeID { get; set; }
    public string PartyTypeName { get; set; } = string.Empty;
    public string PartyName { get; set; } = string.Empty;
    public decimal TotalInvoiceAmount { get; set; }
    public decimal TotalPaidAmount { get; set; }
    public decimal TotalDebtAmount { get; set; }
    public DateTime LastCalculatedAt { get; set; }
}

public class AgingRow
{
    public long PartyID { get; set; }
    public long PartyTypeID { get; set; }
    public string PartyTypeName { get; set; } = string.Empty;
    public string PartyName { get; set; } = string.Empty;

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
