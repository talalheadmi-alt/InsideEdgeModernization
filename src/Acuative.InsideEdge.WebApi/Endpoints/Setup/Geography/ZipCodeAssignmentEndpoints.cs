using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Geography.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Geography;

/// <summary>
/// Zip Code Assignment (legacy menu "Technician Area Assignment"): the zip codes of a technician (emp_zip), assigning,
/// reassigning and erasing them, and the Unassigned Zip popup (sub-form permission btnUnasszip). Not a setup table:
/// hand-written endpoints. The legacy screen has no delete of its own; erase is one of its Save options.
/// </summary>
internal sealed class ZipCodeAssignmentEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.ZipCodeAssignment;
    private const string Unassigned = LegacyMenus.UnassignedZipCodeOperation;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/zip-code-assignment")
            .WithTags("Zip Code Assignment")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("options", GetOptionsAsync)
            .WithName("GetZipAssignmentOptions")
            .WithSummary("The signed-in user's level of the Unassigned Zip popup (None, View or Update).")
            .RequirePermission(Menu, PermissionLevel.View);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("states", GetStatesAsync)
            .WithName("GetZipAssignmentStates")
            .WithSummary("Active states (US) or provinces (CA) of the country.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();
        lookups.MapGet("area-codes", GetAreaCodesAsync)
            .WithName("GetZipAssignmentAreaCodes")
            .WithSummary("The area codes of the zip codes of a state or province.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();
        lookups.MapGet("counties", GetCountiesAsync)
            .WithName("GetZipAssignmentCounties")
            .WithSummary("The counties of the zip codes of a US state.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();
        lookups.MapGet("cities", GetCitiesAsync)
            .WithName("GetZipAssignmentCities")
            .WithSummary("The cities (US) or municipalities (CA) of a state or province.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("technicians", SearchTechniciansAsync)
            .WithName("SearchZipAssignmentTechnicians")
            .WithSummary("Active technicians (at most 1000): digits search the start of the employee id, other text the last name.")
            .RequirePermission(Menu, PermissionLevel.View);
        group.MapGet("technicians/{employeeId:int}", FindTechnicianAsync)
            .WithName("GetZipAssignmentTechnician")
            .WithSummary("An active technician.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapGet("technicians/{employeeId:int}/zip-codes", GetAssignedAsync)
            .WithName("GetZipAssignmentAssignedZipCodes")
            .WithSummary("The zip codes of the technician in the country (paged and sorted).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();
        group.MapPost("technicians/{employeeId:int}/zip-codes/assign", AssignAsync)
            .WithName("AssignZipCodes")
            .WithSummary("Assign the ticked zip codes, or every zip code of the filter with selectAll, to the technician.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPost("technicians/{employeeId:int}/zip-codes/reassign", ReassignAsync)
            .WithName("ReassignZipCodes")
            .WithSummary("Move every zip code of the technician to another technician (rowVersion of a zip code as read).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPost("technicians/{employeeId:int}/zip-codes/erase", EraseAsync)
            .WithName("EraseZipCodes")
            .WithSummary("Erase the zip codes of the technician in the country, or the portion of the filter.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem();
        group.MapPost("zip-codes/search", SearchAsync)
            .WithName("SearchZipAssignmentZipCodes")
            .WithSummary("Retrieve: the zip codes of the filter with the employee that has each of them (paged and sorted).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("unassigned", GetUnassignedAsync)
            .WithName("GetUnassignedZipCodes")
            .WithSummary("Unassigned Zip: the zip codes no technician has, with an optional column filter (paged).")
            .RequirePermission(Menu, Unassigned, PermissionLevel.View)
            .ProducesValidationProblem();
        group.MapPost("unassigned/assign", AssignUnassignedAsync)
            .WithName("AssignUnassignedZipCodes")
            .WithSummary("Unassigned Zip: add each zip code to the technician of its Assign column.")
            .RequirePermission(Menu, Unassigned, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Ok<ZipAssignmentOptions>> GetOptionsAsync(IZipCodeAssignmentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Results<Ok<IReadOnlyList<WarehouseStateOption>>, ProblemHttpResult>> GetStatesAsync(
        string? country, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.GetStatesAsync(country, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<string>>, ProblemHttpResult>> GetAreaCodesAsync(
        string? country, string? state, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.GetAreaCodesAsync(country, state, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<string>>, ProblemHttpResult>> GetCountiesAsync(
        string? state, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.GetCountiesAsync(state, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<string>>, ProblemHttpResult>> GetCitiesAsync(
        string? country, string? state, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.GetCitiesAsync(country, state, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<TechnicianOption>>> SearchTechniciansAsync(
        string? search, IZipCodeAssignmentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.SearchTechniciansAsync(search, ct));

    private static async Task<Results<Ok<TechnicianOption>, ProblemHttpResult>> FindTechnicianAsync(
        int employeeId, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.FindTechnicianAsync(employeeId, ct)).ToOk();

    private static async Task<Results<Ok<PagedResult<AssignedZipCodeDto>>, ProblemHttpResult>> GetAssignedAsync(
        int employeeId, string? country, string? sort, bool? descending, int? page, int? pageSize, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.GetAssignedAsync(employeeId, country, sort, descending ?? false, page ?? 1, pageSize ?? PageRequest.DefaultPageSize, ct)).ToOk();

    private static async Task<Results<Ok<ZipAssignmentSaveResult>, ProblemHttpResult>> AssignAsync(
        int employeeId, AssignZipCodesRequest request, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.AssignAsync(employeeId, request, ct)).ToOk();

    private static async Task<Results<Ok<ZipAssignmentSaveResult>, ProblemHttpResult>> ReassignAsync(
        int employeeId, ReassignZipCodesRequest request, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.ReassignAsync(employeeId, request, ct)).ToOk();

    private static async Task<Results<Ok<ZipAssignmentSaveResult>, ProblemHttpResult>> EraseAsync(
        int employeeId, EraseZipCodesRequest request, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.EraseAsync(employeeId, request, ct)).ToOk();

    private static async Task<Results<Ok<PagedResult<ZipCodeCandidateDto>>, ProblemHttpResult>> SearchAsync(
        SearchZipCodesRequest request, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.SearchAsync(request, ct)).ToOk();

    private static async Task<Results<Ok<PagedResult<UnassignedZipCodeDto>>, ProblemHttpResult>> GetUnassignedAsync(
        string? country, string? column, string? @operator, string? value, int? page, int? pageSize, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.GetUnassignedAsync(country, column, @operator, value, page ?? 1, pageSize ?? PageRequest.DefaultPageSize, ct)).ToOk();

    private static async Task<Results<Ok<ZipAssignmentSaveResult>, ProblemHttpResult>> AssignUnassignedAsync(
        AssignUnassignedZipCodesRequest request, IZipCodeAssignmentService service, CancellationToken ct) =>
        (await service.AssignUnassignedAsync(request, ct)).ToOk();
}
