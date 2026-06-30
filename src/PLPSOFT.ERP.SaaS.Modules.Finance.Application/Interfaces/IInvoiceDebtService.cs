using PLPSOFT.ERP.SaaS.Modules.Finance.Application.DTOs;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;

public interface IInvoiceDebtService
{
    Task<InvoiceDebtDto> CreateDebtFromInvoiceAsync(CreateDebtRequest request);
    Task UpdateDebtStatusAsync(long refTypeId, long refId);
    Task UpdatePaidAmountAsync(long refTypeId, long refId, decimal additionalPaidAmount);
    Task<(IEnumerable<InvoiceDebtDto> Items, int TotalCount)> GetPendingDebtsAsync(DebtFilterDto filter);
    Task<InvoiceDebtDto?> GetDebtDetailAsync(long refTypeId, long refId);
    Task<decimal> GetTotalDebtByPartyAsync(long partyTypeId, long partyId);
    Task<IEnumerable<InvoiceDebtDto>> GetUnpaidInvoicesAsync(long companyId, long partyTypeId, long partyId);
    bool CanModifyDirectly();
}