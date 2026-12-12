using Acuative.InsideEdge.Application.Dashboard.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Dashboard.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Dashboard;

/// <summary>Queries of the home dashboard, registered by AddInfrastructure.</summary>
internal static class DashboardPersistenceRegistration
{
    public static IServiceCollection AddDashboardPersistence(this IServiceCollection services)
    {
        services.AddScoped<IDashboardQueries, DashboardQueries>();
        return services;
    }
}
