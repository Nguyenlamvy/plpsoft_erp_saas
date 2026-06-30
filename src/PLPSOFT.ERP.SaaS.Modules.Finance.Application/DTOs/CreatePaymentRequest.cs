using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;

public class CreatePaymentRequest
{
    public long CompanyID { get; set; }
    public long BranchID { get; set; }
    public string PaymentCode { get; set; } = string.Empty;
    public long PaymentTypeID { get; set; }
    public long PaymentMethodID { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "ID đối tượng phải lớn hơn 0")]
    public long? CustomerID { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "ID đối tượng phải lớn hơn 0")]
    public long? SupplierID { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Số tiền không được âm")]
    public decimal TotalAmount { get; set; }

    public DateTime PaymentDate { get; set; }
    public string? Note { get; set; }
    public long CreatedByUserID { get; set; }
    public List<InvoiceApplyDto>? InvoiceApplies { get; set; }
}

public class InvoiceApplyDto
{
    public long RefTypeID { get; set; }
    public long RefID { get; set; }
    public decimal AppliedAmount { get; set; }
}