using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees;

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
