using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Application.Setup.Employees;

/// <summary>
/// Application services of the Employees screen (legacy menu "Employee"), registered by AddApplication.
/// Generic setup services (IGenericService) and validators are registered automatically and need no line here.
/// </summary>
internal static class EmployeeScreenRegistration
{
    public static IServiceCollection AddEmployeeScreen(this IServiceCollection services) => services
        .AddScoped<IEmployeeService, EmployeeService>()
        .AddScoped<IEmployeeSkillService, EmployeeSkillService>()
        .AddScoped<IEmployeeCreditCardService, EmployeeCreditCardService>();
}
