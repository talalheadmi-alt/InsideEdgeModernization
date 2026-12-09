using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>
/// Queries and stores of the Products screen (legacy menu "Product Maintain"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class ProductPersistenceRegistration
{
    public static IServiceCollection AddProductPersistence(this IServiceCollection services) => services;
}