using System;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;

public class InvoiceDebtDto
{
    public long RefTypeID { get; set; }
    public string? RefTypeName { get; set; }
    public long RefID { get; set; }
    public long CompanyID { get; set; }
    public long PartyTypeID { get; set; }
    public string? PartyTypeName { get; set; }
    public long PartyID { get; set; }
    public string? PartyName { get; set; }
    public decimal InvoiceAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public string? DebtStatus { get; set; }
    public DateTime? DueDate { get; set; }
    public int OverdueDays { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUpdatedAt { get; set; }
}

public class DebtFilterDto
{
    public long? PartyTypeID { get; set; }
    public long? PartyID { get; set; }
    public string? DebtStatus { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class CreateDebtRequest
{
    public long RefTypeID { get; set; }
    public long RefID { get; set; }
    public long CompanyID { get; set; }
    public long PartyTypeID { get; set; }
    public long PartyID { get; set; }
    public decimal InvoiceAmount { get; set; }
    public DateTime? DueDate { get; set; }
}