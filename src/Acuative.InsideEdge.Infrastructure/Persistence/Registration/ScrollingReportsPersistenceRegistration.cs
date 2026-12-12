using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.ScrollingReports;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.ScrollingReports;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>Queries and store of the Scrolling Reports menu screens and their settings, registered by AddInfrastructure.</summary>
internal static class ScrollingReportsPersistenceRegistration
{
    public static IServiceCollection AddScrollingReportsPersistence(this IServiceCollection services)
    {
        services.AddOptions<ScrollingReportOptions>().BindConfiguration(ScrollingReportOptions.SectionName);

        services.AddScoped<ICriticalShipmentQueries, CriticalShipmentQueries>();
        services.AddScoped<IOpenStagingTicketQueries, OpenStagingTicketQueries>();
        services.AddScoped<IPendingCabinetAssemblyQueries, PendingCabinetAssemblyQueries>();

        services.AddScoped<ReleasedProductTicketQueries>();
        services.AddScoped<IReleasedProductTicketQueries>(provider => provider.GetRequiredService<ReleasedProductTicketQueries>());
        services.AddScoped<IReleasedProductTicketStore>(provider => provider.GetRequiredService<ReleasedProductTicketQueries>());
        return services;
    }
}
