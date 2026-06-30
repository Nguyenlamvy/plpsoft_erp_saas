namespace PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;

public class InvoiceDebt
{
    public long RefTypeID { get; set; }
    public long RefID { get; set; }
    public long CompanyID { get; set; }
    public long PartyTypeID { get; set; }
    public long PartyID { get; set; }
    public decimal InvoiceAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public long DebtStatusID { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUpdatedAt { get; set; }
}
