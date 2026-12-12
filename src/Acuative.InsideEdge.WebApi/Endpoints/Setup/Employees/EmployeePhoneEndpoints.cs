using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Employees;

/// <summary>
/// Employee Phone Numbers (legacy menu "EmpPhone"): search an employee, then add, change and delete its phone numbers.
/// Not a setup table: hand-written endpoints, one phone at a time.
/// </summary>
internal sealed class EmployeePhoneEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.EmployeePhone;
    private const string GetPhonesName = "GetEmployeePhones";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/employee-phone-numbers")
            .WithTags("Employee Phone Numbers")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetEmployeesAsync)
            .WithName("GetEmployeePhoneEmployees")
            .WithSummary("Employees with the phone mask of their country (paged): one employee by id, or all employees by type, region and active.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("employees/search", SearchAsync)
            .WithName("SearchEmployeePhoneEmployees")
            .WithSummary("Employees whose last name starts with the text (at most 200).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("{employeeId:int}/phones", GetPhonesAsync)
            .WithName(GetPhonesName)
            .WithSummary("The employee and its phone numbers.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("{employeeId:int}/phones", CreateAsync)
            .WithName("CreateEmployeePhone")
            .WithSummary("Add a phone number to the employee.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("{employeeId:int}/phones/{phoneId:int}", UpdateAsync)
            .WithName("UpdateEmployeePhone")
            .WithSummary("Change a phone number. Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{employeeId:int}/phones/{phoneId:int}", DeleteAsync)
            .WithName("DeleteEmployeePhone")
            .WithSummary("Delete a phone number (the legacy screen deletes them).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesProblem(StatusCodes.Status404NotFound);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("employee-types", GetEmployeeTypesAsync)
            .WithName("GetEmployeePhoneEmployeeTypes")
            .WithSummary("Active employee types.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("regions", GetRegionsAsync)
            .WithName("GetEmployeePhoneRegions")
            .WithSummary("Active regions (zones).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("phone-types", GetPhoneTypesAsync)
            .WithName("GetEmployeePhoneTypeOptions")
            .WithSummary("Active phone types.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("carriers", GetCarriersAsync)
            .WithName("GetEmployeePhoneCarriers")
            .WithSummary("Text message carriers.")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<EmployeePhoneEmployeeDto>>, ProblemHttpResult>> GetEmployeesAsync(
        int? employeeId, string? employeeType, int? region, bool? activeOnly, int? page, int? pageSize, IEmployeePhoneService service, CancellationToken ct) =>
        (await service.GetEmployeesAsync(
            employeeId, employeeType, region, activeOnly ?? false, page ?? 1, pageSize ?? PageRequest.DefaultPageSize, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<EmployeeSearchResult>>> SearchAsync(string? lastName, IEmployeePhoneService service, CancellationToken ct) =>
        TypedResults.Ok(await service.SearchByLastNameAsync(lastName, ct));

    private static async Task<Results<Ok<EmployeePhonesDto>, ProblemHttpResult>> GetPhonesAsync(
        int employeeId, IEmployeePhoneService service, CancellationToken ct) =>
        (await service.GetPhonesAsync(employeeId, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<EmployeePhoneDto>, ProblemHttpResult>> CreateAsync(
        int employeeId, CreateEmployeePhoneRequest request, IEmployeePhoneService service, CancellationToken ct) =>
        (await service.CreateAsync(employeeId, request, ct)).ToCreated(GetPhonesName, dto => new { employeeId = dto.EmployeeId });

    private static async Task<Results<Ok<EmployeePhoneDto>, ProblemHttpResult>> UpdateAsync(
        int employeeId, int phoneId, UpdateEmployeePhoneRequest request, IEmployeePhoneService service, CancellationToken ct) =>
        (await service.UpdateAsync(employeeId, phoneId, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int employeeId, int phoneId, IEmployeePhoneService service, CancellationToken ct) =>
        (await service.DeleteAsync(employeeId, phoneId, ct)).ToNoContent();

    private static async Task<Ok<IReadOnlyList<EmployeeTypeOption>>> GetEmployeeTypesAsync(IEmployeePhoneService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetEmployeeTypesAsync(ct));

    private static async Task<Ok<IReadOnlyList<RegionOption>>> GetRegionsAsync(IEmployeePhoneService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetRegionsAsync(ct));

    private static async Task<Ok<IReadOnlyList<EmployeePhoneTypeOption>>> GetPhoneTypesAsync(IEmployeePhoneService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetPhoneTypesAsync(ct));

    private static async Task<Ok<IReadOnlyList<PhoneCarrierOption>>> GetCarriersAsync(IEmployeePhoneService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetCarriersAsync(ct));
}
