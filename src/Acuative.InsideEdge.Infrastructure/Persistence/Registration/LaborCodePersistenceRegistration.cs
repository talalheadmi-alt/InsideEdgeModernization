using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>
/// Queries and stores of the Labor Codes screen (legacy menu "Labor Codes"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class LaborCodePersistenceRegistration
{
    public static IServiceCollection AddLaborCodePersistence(this IServiceCollection services)
    {
        services.AddScoped<ILaborCodeQueries, LaborCodeQueries>();
        services.AddScoped<LaborRateQueries>();
        services.AddScoped<ILaborRateQueries>(provider => provider.GetRequiredService<LaborRateQueries>());
        services.AddScoped<ILaborRateStore>(provider => provider.GetRequiredService<LaborRateQueries>());
        return services;
    }
}
