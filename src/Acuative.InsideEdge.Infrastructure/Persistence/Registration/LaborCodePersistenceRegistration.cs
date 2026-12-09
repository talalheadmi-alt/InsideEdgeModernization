using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>
/// Queries and stores of the Labor Codes screen (legacy menu "Labor Codes"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class LaborCodePersistenceRegistration
{
    public static IServiceCollection AddLaborCodePersistence(this IServiceCollection services) => services;
}