using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Integrations.Avalara;
using Acuative.InsideEdge.Integrations.B2B;
using Acuative.InsideEdge.Integrations.EzTax;
using Acuative.InsideEdge.Integrations.FedEx;
using Acuative.InsideEdge.Integrations.FieldNation;
using Acuative.InsideEdge.Integrations.Qas;
using Acuative.InsideEdge.Integrations.Ups;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations;

public static class DependencyInjection
{
    public static IServiceCollection AddIntegrations(this IServiceCollection services)
    {
        // Tax engines, resolved by key: TaxEngines.Avalara / TaxEngines.EzTax
        services.AddOptions<AvalaraOptions>().BindConfiguration(AvalaraOptions.SectionName);
        services.AddHttpClient<AvalaraTaxCalculator>((sp, client) =>
            SetBaseAddress(client, sp.GetRequiredService<IOptions<AvalaraOptions>>().Value.BaseUrl));
        services.AddKeyedTransient<ITaxCalculator>(TaxEngines.Avalara,
            (sp, _) => sp.GetRequiredService<AvalaraTaxCalculator>());

        services.AddOptions<EzTaxOptions>().BindConfiguration(EzTaxOptions.SectionName);
        services.AddKeyedTransient<ITaxCalculator, EzTaxCalculator>(TaxEngines.EzTax);

        // Carriers, resolved by key: Carriers.FedEx / Carriers.Ups
        services.AddOptions<FedExOptions>().BindConfiguration(FedExOptions.SectionName);
        services.AddHttpClient<FedExShipmentTracker>((sp, client) =>
            SetBaseAddress(client, sp.GetRequiredService<IOptions<FedExOptions>>().Value.BaseUrl));
        services.AddKeyedTransient<IShipmentTracker>(Carriers.FedEx,
            (sp, _) => sp.GetRequiredService<FedExShipmentTracker>());

        services.AddOptions<UpsOptions>().BindConfiguration(UpsOptions.SectionName);
        services.AddHttpClient<UpsShipmentTracker>((sp, client) =>
            SetBaseAddress(client, sp.GetRequiredService<IOptions<UpsOptions>>().Value.BaseUrl));
        services.AddKeyedTransient<IShipmentTracker>(Carriers.Ups,
            (sp, _) => sp.GetRequiredService<UpsShipmentTracker>());

        // Address verification
        services.AddOptions<QasOptions>().BindConfiguration(QasOptions.SectionName);
        services.AddTransient<IAddressVerifier, QasAddressVerifier>();

        // Technician marketplace
        services.AddOptions<FieldNationOptions>().BindConfiguration(FieldNationOptions.SectionName);
        services.AddHttpClient<IWorkMarketplace, FieldNationWorkMarketplace>((sp, client) =>
            SetBaseAddress(client, sp.GetRequiredService<IOptions<FieldNationOptions>>().Value.ApiBaseUrl));

        // Inbound partner orders through the existing b2b.* stored procedures
        services.AddOptions<B2BOptions>().BindConfiguration(B2BOptions.SectionName);
        services.AddScoped<IB2BGateway, B2BGateway>();

        // TODO: OAuth token handlers (FedEx, UPS, FieldNation) and
        // Microsoft.Extensions.Http.Resilience (.AddStandardResilienceHandler()) on each HttpClient.

        return services;
    }

    private static void SetBaseAddress(HttpClient client, string baseUrl)
    {
        if (!string.IsNullOrWhiteSpace(baseUrl)) client.BaseAddress = new Uri(baseUrl);
    }
}
