using System;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;

public class PaymentInvoiceApply
{
    public long PaymentID { get; set; }
    public long RefTypeID { get; set; }
    public long RefID { get; set; }
    public decimal AppliedAmount { get; set; }
    public DateTime AppliedAt { get; set; }
    public long CreatedByUserID { get; set; }
}
