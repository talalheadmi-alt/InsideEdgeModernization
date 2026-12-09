using Acuative.InsideEdge.Application.Common.Registration;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Menus;
using Acuative.InsideEdge.Application.Identity.Profile;
using Acuative.InsideEdge.Application.Setup.Lookups;
using Acuative.InsideEdge.Application.Setup.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Acuative.InsideEdge.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddEntityServices(typeof(DependencyInjection).Assembly);

        services.AddScoped<LegacyPasswordVerifier>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISetupMetadataService, SetupMetadataService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ISetupLookupService, SetupLookupService>();

        return services;
    }
}
