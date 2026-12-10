using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Setup.Registration;

/// <summary>
/// Application services of the Labor Codes screen (legacy menu "Labor Codes"), registered by AddApplication.
/// Generic setup services (IGenericService) and validators are registered automatically and need no line here.
/// </summary>
internal static class LaborCodeScreenRegistration
{
    public static IServiceCollection AddLaborCodeScreen(this IServiceCollection services)
    {
        // LaborCodeService is an IGenericService and is registered automatically; the labor rates are not.
        services.AddScoped<Services.ILaborRateService, Services.Setup.LaborRateService>();
        return services;
    }
}
