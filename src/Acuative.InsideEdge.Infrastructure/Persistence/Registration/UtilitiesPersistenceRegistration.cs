using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Utilities;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>
/// Queries and stores of the Utilities menu screens and their settings, registered by AddInfrastructure.
/// </summary>
internal static class UtilitiesPersistenceRegistration
{
    public static IServiceCollection AddUtilitiesPersistence(this IServiceCollection services)
    {
        services.AddOptions<UtilityOptions>().BindConfiguration(UtilityOptions.SectionName);
        services.AddOptions<ShipmentTrackingOptions>().BindConfiguration(ShipmentTrackingOptions.SectionName);

        services.AddScoped<IInvoiceExportStore, InvoiceExportQueries>();

        services.AddScoped<LaborCommentQueries>();
        services.AddScoped<ILaborCommentQueries>(provider => provider.GetRequiredService<LaborCommentQueries>());
        services.AddScoped<ILaborCommentStore>(provider => provider.GetRequiredService<LaborCommentQueries>());

        services.AddScoped<IPayrollExportQueries, PayrollExportQueries>();

        services.AddScoped<SalesCommissionQueries>();
        services.AddScoped<ISalesCommissionQueries>(provider => provider.GetRequiredService<SalesCommissionQueries>());
        services.AddScoped<ISalesCommissionStore>(provider => provider.GetRequiredService<SalesCommissionQueries>());

        services.AddScoped<SiteUtilityQueries>();
        services.AddScoped<ISiteUtilityQueries>(provider => provider.GetRequiredService<SiteUtilityQueries>());
        services.AddScoped<ISiteUtilityStore>(provider => provider.GetRequiredService<SiteUtilityQueries>());

        services.AddScoped<ShipmentTrackingQueries>();
        services.AddScoped<IShipmentTrackingQueries>(provider => provider.GetRequiredService<ShipmentTrackingQueries>());
        services.AddScoped<IShipmentTrackingStore>(provider => provider.GetRequiredService<ShipmentTrackingQueries>());
        return services;
    }
}
