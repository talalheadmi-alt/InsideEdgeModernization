using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>
/// Queries and stores of the Trucks screen (legacy menu "Trucks"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class TruckPersistenceRegistration
{
    public static IServiceCollection AddTruckPersistence(this IServiceCollection services)
    {
        services.AddScoped<TruckQueries>();
        services.AddScoped<ITruckQueries>(provider => provider.GetRequiredService<TruckQueries>());
        services.AddScoped<ITruckStore>(provider => provider.GetRequiredService<TruckQueries>());
        return services;
    }
}
