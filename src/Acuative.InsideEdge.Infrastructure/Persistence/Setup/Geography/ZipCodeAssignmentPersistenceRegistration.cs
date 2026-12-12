using Acuative.InsideEdge.Application.Setup.Geography.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Geography.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Geography;

/// <summary>
/// Queries and stores of the Zip Code Assignment screen (legacy menu "Technician Area Assignment"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class ZipCodeAssignmentPersistenceRegistration
{
    public static IServiceCollection AddZipCodeAssignmentPersistence(this IServiceCollection services)
    {
        services.AddScoped<ZipCodeAssignmentQueries>();
        services.AddScoped<IZipCodeAssignmentQueries>(provider => provider.GetRequiredService<ZipCodeAssignmentQueries>());
        services.AddScoped<IZipCodeAssignmentStore>(provider => provider.GetRequiredService<ZipCodeAssignmentQueries>());
        return services;
    }
}
