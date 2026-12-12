using Acuative.InsideEdge.Application.ScrollingReports.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.ScrollingReports.Registration;

/// <summary>
/// Application services of the Scrolling Reports menu screens (Critical Shipments, Open Staging Tickets, Pending
/// Cabinet Assemblies, Released Product Tickets), registered by AddApplication.
/// </summary>
internal static class ScrollingReportsScreenRegistration
{
    public static IServiceCollection AddScrollingReportsScreens(this IServiceCollection services)
    {
        services.AddScoped<ICriticalShipmentService, CriticalShipmentService>();
        services.AddScoped<IOpenStagingTicketService, OpenStagingTicketService>();
        services.AddScoped<IPendingCabinetAssemblyService, PendingCabinetAssemblyService>();
        services.AddScoped<IReleasedProductTicketService, ReleasedProductTicketService>();
        return services;
    }
}
