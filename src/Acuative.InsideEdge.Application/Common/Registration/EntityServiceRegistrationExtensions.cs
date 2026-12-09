using System.Reflection;
using Acuative.InsideEdge.Application.Common.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Common.Registration;

public static class EntityServiceRegistrationExtensions
{
    public static IServiceCollection AddEntityServices(this IServiceCollection services, Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        foreach (var implementation in assembly.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }))
        {
            var contracts = implementation.GetInterfaces().Where(IsEntityServiceContract).ToList();
            if (contracts.Count == 0)
            {
                continue;
            }

            services.AddScoped(implementation);
            foreach (var contract in contracts)
            {
                services.AddScoped(contract, provider => provider.GetRequiredService(implementation));
            }
        }

        return services;
    }

    private static bool IsEntityServiceContract(Type type) =>
        IsGenericService(type) || type.GetInterfaces().Any(IsGenericService);

    private static bool IsGenericService(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IGenericService<,,,>);
}
