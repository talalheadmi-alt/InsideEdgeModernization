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
/// Employee Skill Assignment (legacy menu "Employee Skill Assignment"): the skills of employees, saved as a list of
/// add, update and delete changes (usp_EmpSkillAssign_Save). Not a setup table: hand-written endpoints.
/// </summary>
internal sealed class EmployeeSkillAssignmentEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.EmployeeSkillAssignment;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/employee-skill-assignment")
            .WithTags("Employee Skill Assignment")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("assignments", GetAssignmentsAsync)
            .WithName("GetEmployeeSkillAssignments")
            .WithSummary("The skills of one employee, or of the active employees of a dispatch zone, region and employee type (paged).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("candidates", GetCandidatesAsync)
            .WithName("GetEmployeeSkillCandidates")
            .WithSummary("Active employees of the filter that do not have the skill (skillCode is required).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapPut("assignments", SaveAsync)
            .WithName("SaveEmployeeSkillAssignments")
            .WithSummary("Apply add (A), update (U) and delete (D) changes together. Updates and deletes send the rowVersion they read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("employees/search", SearchAsync)
            .WithName("SearchEmployeeSkillEmployees")
            .WithSummary("Employees whose last name starts with the text (at most 200).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("employees/{employeeId:int}", FindEmployeeAsync)
            .WithName("GetEmployeeSkillEmployee")
            .WithSummary("The name and first employee type of an employee.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("skills", GetSkillsAsync)
            .WithName("GetEmployeeSkillOptions")
            .WithSummary("All employee skill codes with their active flag.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("proficiencies", GetProficiencies)
            .WithName("GetEmployeeSkillProficiencies")
            .WithSummary("The proficiency list: 0.5 to 3.0.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("employee-types", GetEmployeeTypesAsync)
            .WithName("GetEmployeeSkillEmployeeTypes")
            .WithSummary("Active employee types.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("regions", GetRegionsAsync)
            .WithName("GetEmployeeSkillRegions")
            .WithSummary("Active regions (zones).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("dispatch-zones", GetDispatchZonesAsync)
            .WithName("GetEmployeeSkillDispatchZones")
            .WithSummary("Active dispatch zones.")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Ok<PagedResult<EmployeeSkillAssignmentDto>>> GetAssignmentsAsync(
        int? employeeId, int? dispatchZone, int? region, string? employeeType, string? skillCode, int? page, int? pageSize,
        IEmployeeSkillAssignmentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetAssignmentsAsync(
            new EmployeeSkillFilter(employeeId, dispatchZone, region, employeeType, skillCode), page ?? 1, pageSize ?? PageRequest.DefaultPageSize, ct));

    private static async Task<Results<Ok<IReadOnlyList<SkillCandidateDto>>, ProblemHttpResult>> GetCandidatesAsync(
        int? employeeId, int? dispatchZone, int? region, string? employeeType, string? skillCode, IEmployeeSkillAssignmentService service, CancellationToken ct) =>
        (await service.GetCandidatesAsync(new EmployeeSkillFilter(employeeId, dispatchZone, region, employeeType, skillCode), ct)).ToOk();

    private static async Task<Results<Ok<SaveEmployeeSkillsResult>, ProblemHttpResult>> SaveAsync(
        SaveEmployeeSkillsRequest request, IEmployeeSkillAssignmentService service, CancellationToken ct) =>
        (await service.SaveAsync(request, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<EmployeeSearchResult>>> SearchAsync(
        string? lastName, IEmployeeSkillAssignmentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.SearchByLastNameAsync(lastName, ct));

    private static async Task<Results<Ok<EmployeeSearchResult>, ProblemHttpResult>> FindEmployeeAsync(
        int employeeId, IEmployeeSkillAssignmentService service, CancellationToken ct) =>
        (await service.FindEmployeeAsync(employeeId, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<EmployeeSkillOption>>> GetSkillsAsync(IEmployeeSkillAssignmentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetSkillsAsync(ct));

    private static Ok<IReadOnlyList<SkillProficiencyOption>> GetProficiencies(IEmployeeSkillAssignmentService service) =>
        TypedResults.Ok(service.GetProficiencies());

    private static async Task<Ok<IReadOnlyList<EmployeeTypeOption>>> GetEmployeeTypesAsync(IEmployeeSkillAssignmentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetEmployeeTypesAsync(ct));

    private static async Task<Ok<IReadOnlyList<RegionOption>>> GetRegionsAsync(IEmployeeSkillAssignmentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetRegionsAsync(ct));

    private static async Task<Ok<IReadOnlyList<DispatchZoneOption>>> GetDispatchZonesAsync(IEmployeeSkillAssignmentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetDispatchZonesAsync(ct));
}
