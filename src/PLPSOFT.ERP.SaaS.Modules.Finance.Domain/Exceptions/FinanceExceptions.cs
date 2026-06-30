namespace PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Exceptions;

/// <summary>
/// Exception for invalid debt operation (Polymorphism violation)
/// </summary>
public class InvalidDebtOperationException : Exception
{
    public InvalidDebtOperationException(string message) : base(message) { }
    public InvalidDebtOperationException(string message, Exception innerException) 
        : base(message, innerException) { }
}

/// <summary>
/// Exception for invalid PartyTypeID
/// </summary>
public class InvalidPartyTypeException : InvalidDebtOperationException
{
    public long PartyTypeId { get; }

    public InvalidPartyTypeException(long partyTypeId) 
        : base($"Invalid PartyTypeID: {partyTypeId}. Valid values are: Customer (1), Supplier (2).")
    {
        PartyTypeId = partyTypeId;
    }
}

/// <summary>
/// Exception for invalid RefTypeID
/// </summary>
public class InvalidRefTypeException : InvalidDebtOperationException
{
    public long RefTypeId { get; }

    public InvalidRefTypeException(long refTypeId) 
        : base($"Invalid RefTypeID: {refTypeId}. Valid values are: SalesInvoice (1), PurchaseInvoice (2).")
    {
        RefTypeId = refTypeId;
    }
}

/// <summary>
/// Exception for polymorphism violation:
/// Customer can only have Sales Invoice, Supplier can only have Purchase Invoice
/// </summary>
public class PolymorphismViolationException : InvalidDebtOperationException
{
    public long PartyTypeId { get; }
    public long RefTypeId { get; }

    public PolymorphismViolationException(long refTypeId, long partyTypeId) 
        : base($"Polymorphism violation: {GetPartyTypeName(partyTypeId)} cannot have {GetRefTypeName(refTypeId)}. " +
               $"Customer must have Sales Invoice, Supplier must have Purchase Invoice.")
    {
        PartyTypeId = partyTypeId;
        RefTypeId = refTypeId;
    }

    private static string GetPartyTypeName(long partyTypeId)
    {
        return partyTypeId switch
        {
            1 => "Customer",
            2 => "Supplier",
            _ => $"PartyType({partyTypeId})"
        };
    }

    private static string GetRefTypeName(long refTypeId)
    {
        return refTypeId switch
        {
            1 => "Sales Invoice",
            2 => "Purchase Invoice",
            _ => $"RefType({refTypeId})"
        };
    }
}
