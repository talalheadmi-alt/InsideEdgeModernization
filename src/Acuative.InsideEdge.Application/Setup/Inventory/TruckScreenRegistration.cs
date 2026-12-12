using Acuative.InsideEdge.Application.Setup.Inventory.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Setup.Inventory;

/// <summary>
/// Application services of the Trucks screen (legacy menu "Trucks"), registered by AddApplication.
/// Generic setup services (IGenericService) and validators are registered automatically and need no line here.
/// </summary>
internal static class TruckScreenRegistration
{
    public static IServiceCollection AddTruckScreen(this IServiceCollection services)
    {
        services.AddScoped<ITruckService, TruckService>();
        services.AddScoped<ITruckMaintenanceService, TruckMaintenanceService>();
        return services;
    }
}
