using Acuative.InsideEdge.Application.Setup.Services;
using Acuative.InsideEdge.Application.Setup.Services.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Setup.Registration;

/// <summary>
/// Application services of the Products screen (legacy menu "Product Maintain"), registered by AddApplication.
/// Generic setup services (IGenericService) and validators are registered automatically and need no line here.
/// </summary>
internal static class ProductScreenRegistration
{
    public static IServiceCollection AddProductScreen(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IProductComponentService, ProductComponentService>();
        services.AddScoped<IProductCommentService, ProductCommentService>();
        return services;
    }
}
