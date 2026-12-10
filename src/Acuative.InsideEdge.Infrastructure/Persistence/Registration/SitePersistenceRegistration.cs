using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>
/// Queries and stores of the Sites screen (legacy menu "Sites"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class SitePersistenceRegistration
{
    public static IServiceCollection AddSitePersistence(this IServiceCollection services) => services;
}