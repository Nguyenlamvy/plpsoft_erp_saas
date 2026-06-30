using System;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;

public class Payment
{
    public long PaymentID { get; set; }
    public long CompanyID { get; set; }
    public long BranchID { get; set; }
    public string PaymentCode { get; set; } = string.Empty;
    public long PaymentTypeID { get; set; }
    public long PaymentMethodID { get; set; }
    public long? CustomerID { get; set; }
    public long? SupplierID { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime PaymentDate { get; set; }
    public long PaymentStatusID { get; set; }
    public long? CurrencyID { get; set; }
    public decimal? ExchangeRate { get; set; }
    public long CreatedByUserID { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Note { get; set; }
}
