using System;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;

public class CustomerSupplierLedger
{
    public long LedgerEntryID { get; set; }
    public long CompanyID { get; set; }
    public long BranchID { get; set; }
    public long PartyTypeID { get; set; }
    public long PartyID { get; set; }
    public long RefTypeID { get; set; }
    public long RefID { get; set; }
    public DateTime TransactionDate { get; set; }
    public decimal IncreaseAmount { get; set; }
    public decimal DecreaseAmount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? Note { get; set; }
    public long CreatedByUserID { get; set; }
    public DateTime CreatedAt { get; set; }
}
