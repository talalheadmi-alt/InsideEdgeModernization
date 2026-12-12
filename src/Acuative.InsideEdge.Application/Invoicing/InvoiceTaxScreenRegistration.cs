using Acuative.InsideEdge.Application.Invoicing.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Invoicing;

/// <summary>
/// The invoice tax run. Only the Avalara engine is registered: the EZTax engine (communication invoices) needs the
/// Billsoft SOAP client, so with InvoiceTax:PostToEzTax on a communication invoice ends in Error (Sales Tax) status.
/// </summary>
internal static class InvoiceTaxScreenRegistration
{
    public static IServiceCollection AddInvoiceTaxScreen(this IServiceCollection services)
    {
        services.AddScoped<IInvoiceTaxEngine, AvalaraInvoiceTaxEngine>();
        services.AddScoped<IInvoiceTaxService, InvoiceTaxService>();
        return services;
    }
}
