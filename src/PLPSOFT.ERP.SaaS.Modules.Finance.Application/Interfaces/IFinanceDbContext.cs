using Microsoft.EntityFrameworkCore;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;

public interface IFinanceDbContext
{
    DbSet<InvoiceDebt> InvoiceDebts { get; set; }
    DbSet<Payment> Payments { get; set; }
    DbSet<PaymentInvoiceApply> PaymentInvoiceApplies { get; set; }
    DbSet<CustomerSupplierLedger> CustomerSupplierLedger { get; set; }
    DbSet<PartyDebt> PartyDebts { get; set; }
    
    Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade Database { get; }
    Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
