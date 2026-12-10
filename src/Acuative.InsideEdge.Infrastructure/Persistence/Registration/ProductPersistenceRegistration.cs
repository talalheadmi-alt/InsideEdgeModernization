using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>
/// Queries and stores of the Products screen (legacy menu "Product Maintain"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class ProductPersistenceRegistration
{
    public static IServiceCollection AddProductPersistence(this IServiceCollection services)
    {
        services.AddScoped<ProductQueries>();
        services.AddScoped<IProductQueries>(provider => provider.GetRequiredService<ProductQueries>());
        services.AddScoped<IProductStore>(provider => provider.GetRequiredService<ProductQueries>());
        return services;
    }
}
