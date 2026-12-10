using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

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
