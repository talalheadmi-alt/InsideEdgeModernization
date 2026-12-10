using Acuative.InsideEdge.Application.Setup.Services;
using Acuative.InsideEdge.Application.Setup.Services.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Setup.Registration;

/// <summary>
/// Application services of the Sites screen (legacy menu "Sites"), registered by AddApplication.
/// Generic setup services (IGenericService) and validators are registered automatically and need no line here.
/// </summary>
internal static class SiteScreenRegistration
{
    public static IServiceCollection AddSiteScreen(this IServiceCollection services)
    {
        services.AddScoped<ISiteService, SiteService>();
        services.AddScoped<ISiteContactService, SiteContactService>();
        services.AddScoped<ISiteCommentService, SiteCommentService>();
        return services;
    }
}
