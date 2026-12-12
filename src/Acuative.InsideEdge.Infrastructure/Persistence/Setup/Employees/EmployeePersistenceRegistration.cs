using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees;

/// <summary>
/// Queries and stores of the Employees screen (legacy menu "Employee"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class EmployeePersistenceRegistration
{
    public static IServiceCollection AddEmployeePersistence(this IServiceCollection services)
    {
        services.AddScoped<EmployeeQueries>();
        services.AddScoped<IEmployeeQueries>(provider => provider.GetRequiredService<EmployeeQueries>());
        services.AddScoped<IEmployeeStore>(provider => provider.GetRequiredService<EmployeeQueries>());
        return services;
    }
}
