using Acuative.InsideEdge.Application.Invoicing;
using Acuative.InsideEdge.Application.Invoicing.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Invoicing.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Invoicing;

/// <summary>The invoice tax run's store and settings, registered by AddInfrastructure.</summary>
internal static class InvoicingPersistenceRegistration
{
    public static IServiceCollection AddInvoicingPersistence(this IServiceCollection services)
    {
        services.AddOptions<InvoiceTaxOptions>().BindConfiguration(InvoiceTaxOptions.SectionName);
        services.AddScoped<IInvoiceTaxStore, InvoiceTaxQueries>();
        return services;
    }
}
