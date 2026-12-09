using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Registration;

/// <summary>
/// Queries and stores of the Shift Template screen (legacy menu "EmpShiftTemplate"), registered by AddInfrastructure.
/// Read repositories that derive from DapperReadRepository are registered automatically and need no line here.
/// </summary>
internal static class ShiftTemplatePersistenceRegistration
{
    public static IServiceCollection AddShiftTemplatePersistence(this IServiceCollection services)
    {
        services.AddScoped<ShiftTemplateQueries>();
        services.AddScoped<IShiftTemplateQueries>(provider => provider.GetRequiredService<ShiftTemplateQueries>());
        services.AddScoped<IShiftTemplateStore>(provider => provider.GetRequiredService<ShiftTemplateQueries>());
        return services;
    }
}
