using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>
/// Queries and stores of the Employees screen (legacy menu "Employee"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class EmployeePersistenceRegistration
{
    public static IServiceCollection AddEmployeePersistence(this IServiceCollection services) => services;
}