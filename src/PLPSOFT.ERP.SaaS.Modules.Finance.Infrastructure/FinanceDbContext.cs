using Microsoft.EntityFrameworkCore;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Entities;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Infrastructure;

public class FinanceDbContext : DbContext, IFinanceDbContext
{
    public FinanceDbContext(DbContextOptions<FinanceDbContext> options) : base(options)
    {
    }

    public Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        return Database.BeginTransactionAsync(cancellationToken);
    }

    public DbSet<InvoiceDebt> InvoiceDebts { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<PaymentInvoiceApply> PaymentInvoiceApplies { get; set; }
    public DbSet<CustomerSupplierLedger> CustomerSupplierLedger { get; set; }
    public DbSet<PartyDebt> PartyDebts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<InvoiceDebt>(builder =>
        {
            builder.ToTable("InvoiceDebts");
            builder.HasKey(e => new { e.RefTypeID, e.RefID });
            builder.Property(e => e.InvoiceAmount).HasPrecision(18, 2);
            builder.Property(e => e.PaidAmount).HasPrecision(18, 2);
            builder.Property(e => e.RemainingAmount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Payment>(builder =>
        {
            builder.ToTable("Payments");
            builder.HasKey(e => e.PaymentID);
            builder.Property(e => e.PaymentCode).IsRequired().HasMaxLength(50);
            builder.HasIndex(e => new { e.CompanyID, e.PaymentCode }).IsUnique();
            builder.Property(e => e.TotalAmount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<PaymentInvoiceApply>(builder =>
        {
            builder.ToTable("PaymentInvoiceApplies");
            builder.HasKey(e => new { e.PaymentID, e.RefTypeID, e.RefID });
            builder.Property(e => e.AppliedAmount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<CustomerSupplierLedger>(builder =>
        {
            builder.ToTable("CustomerSupplierLedger");
            builder.HasKey(e => e.LedgerEntryID);
            builder.Property(e => e.IncreaseAmount).HasPrecision(18, 2);
            builder.Property(e => e.DecreaseAmount).HasPrecision(18, 2);
            builder.Property(e => e.BalanceAfter).HasPrecision(18, 2);
        });

        modelBuilder.Entity<PartyDebt>(builder =>
        {
            builder.ToTable("PartyDebts");
            builder.HasKey(e => new { e.CompanyID, e.PartyTypeID, e.PartyID });
            builder.Property(e => e.TotalInvoiceAmount).HasPrecision(18, 2);
            builder.Property(e => e.TotalPaidAmount).HasPrecision(18, 2);
            builder.Property(e => e.TotalDebtAmount).HasPrecision(18, 2);
        });
    }
}
