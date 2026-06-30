using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PLPSOFT.ERP.SaaS.Modules.Finance.Application.Interfaces;
using PLPSOFT.ERP.SaaS.Modules.Finance.Domain.Interfaces;
using PLPSOFT.ERP.SaaS.Modules.Finance.Infrastructure.Repositories;
using PLPSOFT.ERP.SaaS.Modules.Finance.Infrastructure.Validators;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<FinanceDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IFinanceDbContext>(provider => provider.GetRequiredService<FinanceDbContext>());
        
        // Register validators for polymorphism safety
        services.AddScoped<IDebtValidator, DebtValidator>();
        
        // Register repositories with validator
        services.AddScoped<IDebtRepository>(sp => new DebtRepository(connectionString, sp.GetRequiredService<IDebtValidator>()));
        services.AddScoped<IFinanceUnitOfWork, FinanceUnitOfWork>();
        return services;
    }
}

