using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Interfaces;

/// <summary>
/// Interface for debt validation to ensure Polymorphism safety
/// Validates: PartyTypeID, RefTypeID, and their relationship
/// </summary>
public interface IDebtValidator
{
    /// <summary>
    /// Validates if PartyTypeID is valid (Customer=1 or Supplier=2)
    /// </summary>
    void ValidatePartyType(long partyTypeId);

    /// <summary>
    /// Validates if RefTypeID is valid (SalesInvoice=1 or PurchaseInvoice=2)
    /// </summary>
    void ValidateRefType(long refTypeId);

    /// <summary>
    /// Validates polymorphic relationship: 
    /// Customer (1) can only have SalesInvoice (1)
    /// Supplier (2) can only have PurchaseInvoice (2)
    /// </summary>
    void ValidatePolymorphism(long refTypeId, long partyTypeId);

    /// <summary>
    /// Validates complete InvoiceDebt entity for safety
    /// </summary>
    void ValidateInvoiceDebt(InvoiceDebt debt);

    /// <summary>
    /// Validates complete PartyDebt entity for safety
    /// </summary>
    void ValidatePartyDebt(PartyDebt debt);
}
