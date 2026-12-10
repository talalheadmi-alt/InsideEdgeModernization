using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>
/// Queries and stores of the Employee Sales Quota screen (legacy menu "EmpSalesCommission"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class EmployeeSalesQuotaPersistenceRegistration
{
    public static IServiceCollection AddEmployeeSalesQuotaPersistence(this IServiceCollection services)
    {
        services.AddScoped<EmployeeSalesQuotaQueries>();
        services.AddScoped<IEmployeeSalesQuotaQueries>(provider => provider.GetRequiredService<EmployeeSalesQuotaQueries>());
        services.AddScoped<IEmployeeSalesQuotaStore>(provider => provider.GetRequiredService<EmployeeSalesQuotaQueries>());
        return services;
    }
}
