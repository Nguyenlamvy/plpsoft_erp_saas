using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Constants;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Exceptions;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Interfaces;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Infrastructure.Validators;

/// <summary>
/// Implementation of debt validation with strict Polymorphism checks
/// Prevents: Customer debt assigned to Supplier, wrong invoice types, etc.
/// </summary>
public class DebtValidator : IDebtValidator
{
    /// <summary>
    /// Validates PartyTypeID: Must be Customer (1) or Supplier (2)
    /// </summary>
    public void ValidatePartyType(long partyTypeId)
    {
        if (!FinanceConstants.PartyType.IsValid(partyTypeId))
        {
            throw new InvalidPartyTypeException(partyTypeId);
        }
    }

    /// <summary>
    /// Validates RefTypeID: Must be SalesInvoice (1) or PurchaseInvoice (2)
    /// </summary>
    public void ValidateRefType(long refTypeId)
    {
        if (!FinanceConstants.RefType.IsValid(refTypeId))
            throw new InvalidRefTypeException(refTypeId);
    }

    /// <summary>
    /// Validates Polymorphic relationship:
    /// - Customer (1) must have SalesInvoice (1)
    /// - Supplier (2) must have PurchaseInvoice (2)
    /// </summary>
    public void ValidatePolymorphism(long refTypeId, long partyTypeId)
    {
        ValidateRefType(refTypeId);
        ValidatePartyType(partyTypeId);

        if (!FinanceConstants.RefType.IsValidForPartyType(refTypeId, partyTypeId))
        {
            throw new PolymorphismViolationException(refTypeId, partyTypeId);
        }
    }

    /// <summary>
    /// Validates complete InvoiceDebt entity:
    /// - Checks PartyTypeID validity
    /// - Checks RefTypeID validity
    /// - Checks Polymorphic relationship
    /// - Checks amounts validity
    /// </summary>
    public void ValidateInvoiceDebt(InvoiceDebt debt)
    {
        if (debt == null)
        {
            throw new InvalidDebtOperationException("InvoiceDebt entity cannot be null.");
        }

        // Validate polymorphic relationship
        ValidatePolymorphism(debt.RefTypeID, debt.PartyTypeID);

        // Validate amounts
        if (debt.InvoiceAmount <= 0)
        {
            throw new InvalidDebtOperationException("InvoiceAmount must be greater than 0.");
        }

        if (debt.PaidAmount < 0)
        {
            throw new InvalidDebtOperationException("PaidAmount cannot be negative.");
        }

        if (debt.PaidAmount > debt.InvoiceAmount)
        {
            throw new InvalidDebtOperationException("PaidAmount cannot exceed InvoiceAmount.");
        }

        if (debt.RemainingAmount < 0)
        {
            throw new InvalidDebtOperationException("RemainingAmount cannot be negative.");
        }

        var calculatedRemaining = debt.InvoiceAmount - debt.PaidAmount;
        if (Math.Abs(debt.RemainingAmount - calculatedRemaining) > 0.01m)
        {
            throw new InvalidDebtOperationException(
                $"RemainingAmount inconsistency: Expected {calculatedRemaining}, but got {debt.RemainingAmount}");
        }

        // Validate RefID
        if (debt.RefID <= 0)
        {
            throw new InvalidDebtOperationException("RefID must be greater than 0.");
        }

        // Validate CompanyID
        if (debt.CompanyID <= 0)
        {
            throw new InvalidDebtOperationException("CompanyID must be greater than 0.");
        }

        // Validate PartyID
        if (debt.PartyID <= 0)
        {
            throw new InvalidDebtOperationException("PartyID must be greater than 0.");
        }
    }

    /// <summary>
    /// Validates complete PartyDebt entity:
    /// - Checks PartyTypeID validity
    /// - Checks amounts validity
    /// </summary>
    public void ValidatePartyDebt(PartyDebt debt)
    {
        if (debt == null)
        {
            throw new InvalidDebtOperationException("PartyDebt entity cannot be null.");
        }

        // Validate PartyType
        ValidatePartyType(debt.PartyTypeID);

        // Validate amounts
        if (debt.TotalInvoiceAmount < 0)
        {
            throw new InvalidDebtOperationException("TotalInvoiceAmount cannot be negative.");
        }

        if (debt.TotalPaidAmount < 0)
        {
            throw new InvalidDebtOperationException("TotalPaidAmount cannot be negative.");
        }

        if (debt.TotalPaidAmount > debt.TotalInvoiceAmount)
        {
            throw new InvalidDebtOperationException("TotalPaidAmount cannot exceed TotalInvoiceAmount.");
        }

        if (debt.TotalDebtAmount < 0)
        {
            throw new InvalidDebtOperationException("TotalDebtAmount cannot be negative.");
        }

        var calculatedDebt = debt.TotalInvoiceAmount - debt.TotalPaidAmount;
        if (Math.Abs(debt.TotalDebtAmount - calculatedDebt) > 0.01m)
        {
            throw new InvalidDebtOperationException(
                $"TotalDebtAmount inconsistency: Expected {calculatedDebt}, but got {debt.TotalDebtAmount}");
        }

        // Validate CompanyID
        if (debt.CompanyID <= 0)
        {
            throw new InvalidDebtOperationException("CompanyID must be greater than 0.");
        }

        // Validate PartyID
        if (debt.PartyID <= 0)
        {
            throw new InvalidDebtOperationException("PartyID must be greater than 0.");
        }
    }
}
