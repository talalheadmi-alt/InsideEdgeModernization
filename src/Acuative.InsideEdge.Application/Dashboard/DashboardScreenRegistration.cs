using Acuative.InsideEdge.Application.Dashboard.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Dashboard;

/// <summary>Application services of the home dashboard, registered by AddApplication.</summary>
internal static class DashboardScreenRegistration
{
    public static IServiceCollection AddDashboardScreen(this IServiceCollection services)
    {
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
