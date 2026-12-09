using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Common.Registration;

public static class OverrideRegistrationExtensions
{
    public static IServiceCollection AddOverrides(this IServiceCollection services, Assembly assembly, Type openBaseType, Type openServiceType)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(openBaseType);
        ArgumentNullException.ThrowIfNull(openServiceType);

        foreach (var type in assembly.GetTypes())
        {
            if (!type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition || FindClosedBase(type, openBaseType) is not { } closedBase)
            {
                continue;
            }

            var serviceType = openServiceType.MakeGenericType(closedBase.GetGenericArguments());
            services.AddScoped(type);
            services.AddScoped(serviceType, provider => provider.GetRequiredService(type));

            foreach (var ownInterface in type.GetInterfaces().Except(closedBase.GetInterfaces()))
            {
                services.AddScoped(ownInterface, provider => provider.GetRequiredService(type));
            }
        }

        return services;
    }

    private static Type? FindClosedBase(Type type, Type openBaseType)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == openBaseType)
            {
                return current;
            }
        }

        return null;
    }
}
