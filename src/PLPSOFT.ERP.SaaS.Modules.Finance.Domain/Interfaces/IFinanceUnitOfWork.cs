namespace PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Interfaces;

public interface IFinanceUnitOfWork : IDisposable
{
    IDebtRepository Debts { get; }
    Task<int> SaveChangesAsync();
}
