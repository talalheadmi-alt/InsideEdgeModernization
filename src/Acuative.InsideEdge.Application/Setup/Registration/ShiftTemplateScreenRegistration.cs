using Acuative.InsideEdge.Application.Setup.Services;
using Acuative.InsideEdge.Application.Setup.Services.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Setup.Registration;

/// <summary>
/// Application services of the Shift Template screen (legacy menu "EmpShiftTemplate"), registered by AddApplication.
/// Generic setup services (IGenericService) and validators are registered automatically and need no line here.
/// </summary>
internal static class ShiftTemplateScreenRegistration
{
    public static IServiceCollection AddShiftTemplateScreen(this IServiceCollection services)
    {
        services.AddScoped<IShiftTemplateService, ShiftTemplateService>();
        return services;
    }
}
