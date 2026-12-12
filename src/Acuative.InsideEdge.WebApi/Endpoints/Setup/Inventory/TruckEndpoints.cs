using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Inventory;

/// <summary>
/// Trucks (legacy menu "Trucks") with the History popup and the Truck Maintenance popup, which needs the legacy
/// sub-form permission "TruckMaintain" of the menu. Hand-written; no DELETE of a truck (deactivate with
/// activeIndicator = N).
/// </summary>
internal sealed class TruckEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.Truck;
    private const string Maintenance = LegacyMenus.TruckMaintenanceOperation;
    private const string GetName = "GetTruck";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/trucks")
            .WithTags("Trucks")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetTruckList")
            .WithSummary("List trucks (paged; legacy Search By: ?searchBy=employeeId|employeeLastName|truckNumber|vin&search=...; sortBy, desc, activeOnly).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{truckId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one truck with its assigned employee.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateTruck")
            .WithSummary("Create a truck and assign it to an employee (legacy usp_Trucks_Save and usp_Trucks_AssignedTo).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{truckId:int}", UpdateAsync)
            .WithName("UpdateTruck")
            .WithSummary("Update a truck and its assigned employee (assignedEmployeeId null unassigns). Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("{truckId:int}/history", GetHistoryAsync)
            .WithName("GetTruckHistory")
            .WithSummary("The assignment history of the truck (truck_chg).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("options", GetOptionsAsync)
            .WithName("GetTruckOptions")
            .WithSummary("The user's sub-form permission maintenancePermission (TruckMaintain).")
            .RequirePermission(Menu, PermissionLevel.View);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("employees", SearchEmployeesAsync)
            .WithName("GetTruckEmployeeOptions")
            .WithSummary("Active employees whose last name, first name or id starts with ?search= (at most 50), with the truck each one has.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("employees/{employeeId:int}", GetEmployeeAsync)
            .WithName("GetTruckEmployeeOption")
            .WithSummary("One employee, active or not, with the truck the employee has.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        var maintenance = group.MapGroup("{truckId:int}/maintenance");
        maintenance.MapGet("", GetMaintenanceAsync)
            .WithName("GetTruckMaintenance")
            .WithSummary("The maintenance records of the truck, newest first.")
            .RequirePermission(Menu, Maintenance, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        maintenance.MapPost("", CreateMaintenanceAsync)
            .WithName("CreateTruckMaintenance")
            .WithSummary("Add a maintenance record (its key is the date plus the server time).")
            .RequirePermission(Menu, Maintenance, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        maintenance.MapPut("{maintenanceDate:datetime}", UpdateMaintenanceAsync)
            .WithName("UpdateTruckMaintenance")
            .WithSummary("Update a maintenance record (the route has its maintenanceDate as read). Send the rowVersion you read.")
            .RequirePermission(Menu, Maintenance, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        maintenance.MapDelete("{maintenanceDate:datetime}", DeleteMaintenanceAsync)
            .WithName("DeleteTruckMaintenance")
            .WithSummary("Delete a maintenance record. Send its rowVersion in If-Match.")
            .RequirePermission(Menu, Maintenance, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<TruckDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] TruckListParameters parameters, ITruckService service, CancellationToken ct) =>
        (await service.GetPageAsync(parameters.ToQuery(), ct)).ToOk();

    private static async Task<Results<Ok<TruckDto>, ProblemHttpResult>> GetAsync(int truckId, ITruckService service, CancellationToken ct) =>
        (await service.GetAsync(truckId, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<TruckDto>, ProblemHttpResult>> CreateAsync(
        CreateTruckRequest request, ITruckService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { truckId = dto.TruckId });

    private static async Task<Results<Ok<TruckDto>, ProblemHttpResult>> UpdateAsync(
        int truckId, UpdateTruckRequest request, ITruckService service, CancellationToken ct) =>
        (await service.UpdateAsync(truckId, request, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<TruckHistoryDto>>, ProblemHttpResult>> GetHistoryAsync(
        int truckId, ITruckService service, CancellationToken ct) =>
        (await service.GetHistoryAsync(truckId, ct)).ToOk();

    private static async Task<Ok<TruckOptions>> GetOptionsAsync(ITruckService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Ok<IReadOnlyList<TruckEmployeeOption>>> SearchEmployeesAsync(string? search, ITruckService service, CancellationToken ct) =>
        TypedResults.Ok(await service.SearchEmployeesAsync(search, ct));

    private static async Task<Results<Ok<TruckEmployeeOption>, ProblemHttpResult>> GetEmployeeAsync(
        int employeeId, ITruckService service, CancellationToken ct) =>
        (await service.GetEmployeeAsync(employeeId, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<TruckMaintenanceDto>>, ProblemHttpResult>> GetMaintenanceAsync(
        int truckId, ITruckMaintenanceService service, CancellationToken ct) =>
        (await service.GetAsync(truckId, ct)).ToOk();

    private static async Task<Results<Ok<TruckMaintenanceDto>, ProblemHttpResult>> CreateMaintenanceAsync(
        int truckId, SaveTruckMaintenanceRequest request, ITruckMaintenanceService service, CancellationToken ct) =>
        (await service.CreateAsync(truckId, request, ct)).ToOk();

    private static async Task<Results<Ok<TruckMaintenanceDto>, ProblemHttpResult>> UpdateMaintenanceAsync(
        int truckId, DateTime maintenanceDate, SaveTruckMaintenanceRequest request, ITruckMaintenanceService service, CancellationToken ct) =>
        (await service.UpdateAsync(truckId, maintenanceDate, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteMaintenanceAsync(
        int truckId, DateTime maintenanceDate, [FromHeader(Name = "If-Match")] string? ifMatch, ITruckMaintenanceService service, CancellationToken ct) =>
        (await service.DeleteAsync(truckId, maintenanceDate, RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();

    /// <summary>The query string of the truck list.</summary>
    internal sealed class TruckListParameters
    {
        [FromQuery(Name = "page")]
        public int? Page { get; set; }

        [FromQuery(Name = "pageSize")]
        public int? PageSize { get; set; }

        [FromQuery(Name = "sortBy")]
        public string? SortBy { get; set; }

        [FromQuery(Name = "desc")]
        public bool? Descending { get; set; }

        [FromQuery(Name = "activeOnly")]
        public bool? ActiveOnly { get; set; }

        [FromQuery(Name = "searchBy")]
        public string? SearchBy { get; set; }

        [FromQuery(Name = "search")]
        public string? Search { get; set; }

        public TruckListQuery ToQuery() => new()
        {
            Page = Page ?? 1,
            PageSize = PageSize ?? PageRequest.DefaultPageSize,
            SortBy = SortBy,
            Descending = Descending ?? false,
            ActiveOnly = ActiveOnly ?? false,
            SearchBy = SearchBy,
            Search = Search,
        };
    }
}
