using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Interfaces;
using PLPSOFT.ERP.SaaS.Modules.Finance.Infrastructure.Repositories;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Infrastructure;

public class FinanceUnitOfWork : IFinanceUnitOfWork
{
    private readonly FinanceDbContext _dbContext;
    public IDebtRepository Debts { get; }

    public FinanceUnitOfWork(FinanceDbContext dbContext, IDebtRepository debts)
    {
        _dbContext = dbContext;
        Debts = debts;
    }

    public Task<int> SaveChangesAsync() => _dbContext.SaveChangesAsync();
    public void Dispose() => _dbContext.Dispose();
}
