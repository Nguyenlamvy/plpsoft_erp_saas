using System;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;

public class PartyDebt
{
    public long CompanyID { get; set; }
    public long PartyTypeID { get; set; }
    public long PartyID { get; set; }
    public decimal TotalInvoiceAmount { get; set; }
    public decimal TotalPaidAmount { get; set; }
    public decimal TotalDebtAmount { get; set; }
    public DateTime LastCalculatedAt { get; set; }
}
