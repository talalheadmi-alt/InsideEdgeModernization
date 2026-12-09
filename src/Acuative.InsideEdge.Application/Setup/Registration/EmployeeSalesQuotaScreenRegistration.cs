using Acuative.InsideEdge.Application.Setup.Services;
using Acuative.InsideEdge.Application.Setup.Services.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Setup.Registration;

/// <summary>
/// Application services of the Employee Sales Quota screen (legacy menu "EmpSalesCommission"), registered by AddApplication.
/// Generic setup services (IGenericService) and validators are registered automatically and need no line here.
/// </summary>
internal static class EmployeeSalesQuotaScreenRegistration
{
    public static IServiceCollection AddEmployeeSalesQuotaScreen(this IServiceCollection services) =>
        services.AddScoped<IEmployeeSalesQuotaService, EmployeeSalesQuotaService>();
}
