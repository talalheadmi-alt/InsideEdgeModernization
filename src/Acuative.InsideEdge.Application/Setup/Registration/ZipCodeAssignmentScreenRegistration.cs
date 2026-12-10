using Acuative.InsideEdge.Application.Setup.Services;
using Acuative.InsideEdge.Application.Setup.Services.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Setup.Registration;

/// <summary>
/// Application services of the Zip Code Assignment screen (legacy menu "Technician Area Assignment"), registered by AddApplication.
/// Generic setup services (IGenericService) and validators are registered automatically and need no line here.
/// </summary>
internal static class ZipCodeAssignmentScreenRegistration
{
    public static IServiceCollection AddZipCodeAssignmentScreen(this IServiceCollection services)
    {
        services.AddScoped<IZipCodeAssignmentService, ZipCodeAssignmentService>();
        return services;
    }
}
