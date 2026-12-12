using Acuative.InsideEdge.Application.Utilities.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Utilities.Registration;

/// <summary>
/// Application services of the Utilities menu screens (Export Invoices, Mass Update Labor Comments, Payroll Export,
/// Calculate Sales Commission, Site Utility, Shipment Tracking), registered by AddApplication.
/// </summary>
internal static class UtilitiesScreenRegistration
{
    public static IServiceCollection AddUtilitiesScreens(this IServiceCollection services)
    {
        services.AddScoped<IExportInvoicesService, ExportInvoicesService>();
        services.AddScoped<ILaborCommentService, LaborCommentService>();
        services.AddScoped<IPayrollExportService, PayrollExportService>();
        services.AddScoped<ISalesCommissionService, SalesCommissionService>();
        services.AddScoped<ISiteUtilityService, SiteUtilityService>();
        services.AddScoped<IShipmentTrackingService, ShipmentTrackingService>();
        return services;
    }
}
