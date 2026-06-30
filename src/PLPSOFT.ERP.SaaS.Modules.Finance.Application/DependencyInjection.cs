using Microsoft.Extensions.DependencyInjection;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.Services;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceApplication(this IServiceCollection services)
    {
        services.AddScoped<IDebtService, DebtService>();
        services.AddScoped<IInvoiceDebtService, InvoiceDebtService>();
        services.AddScoped<IPaymentService, PaymentService>();
        // Sổ chi tiết công nợ (Append-Only Ledger) — bút toán tự động, không CRUD trực tiếp
        services.AddScoped<ILedgerService, LedgerService>();
        // Snapshot tổng nợ & Aging Report
        services.AddScoped<IPartyDebtService, PartyDebtService>();
        return services;
    }
}
