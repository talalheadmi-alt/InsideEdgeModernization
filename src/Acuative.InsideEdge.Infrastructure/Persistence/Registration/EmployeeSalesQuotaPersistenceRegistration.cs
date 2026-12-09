using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>
/// Queries and stores of the Employee Sales Quota screen (legacy menu "EmpSalesCommission"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class EmployeeSalesQuotaPersistenceRegistration
{
    public static IServiceCollection AddEmployeeSalesQuotaPersistence(this IServiceCollection services) => services;
}