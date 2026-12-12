using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory;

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
