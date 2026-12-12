using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Security;

/// <summary>Operations Master (legacy menu "Operations Master"): the operations of the menus (dbo.operation). Hand-written endpoints.</summary>
internal sealed class OperationMasterEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.OperationsMaster;
    private const string GetName = "GetOperation";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/operations")
            .WithTags("Operations Master")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetPageAsync)
            .WithName("GetOperations")
            .WithSummary("A page of the operations ordered by menu and name (?search=&menuOperations=true&page=&pageSize=); the menus' own operations only with menuOperations=true.")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("{operId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("One operation.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateOperation")
            .WithSummary("Create an operation; every role gets None on it.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem();

        group.MapPut("{operId:int}", UpdateAsync)
            .WithName("UpdateOperation")
            .WithSummary("Update an operation. Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{operId:int}", DeleteAsync)
            .WithName("DeleteOperation")
            .WithSummary("Delete an operation and its permissions (not the menu's own operation).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("lookups/menus", GetMenusAsync)
            .WithName("GetOperationMenus")
            .WithSummary("Every menu item ordered by name (the Menu Name list).")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Ok<PagedResult<OperationDto>>> GetPageAsync(
        string? search, bool? menuOperations, int? page, int? pageSize, IOperationMasterService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetPageAsync(new PageRequest { Page = page ?? 1, PageSize = pageSize ?? PageRequest.DefaultPageSize, Search = search }, menuOperations ?? false, ct));

    private static async Task<Results<Ok<OperationDto>, ProblemHttpResult>> GetAsync(int operId, IOperationMasterService service, CancellationToken ct) =>
        (await service.GetAsync(operId, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<OperationDto>, ProblemHttpResult>> CreateAsync(
        CreateOperationRequest request, IOperationMasterService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { operId = dto.OperId });

    private static async Task<Results<Ok<OperationDto>, ProblemHttpResult>> UpdateAsync(
        int operId, UpdateOperationRequest request, IOperationMasterService service, CancellationToken ct) =>
        (await service.UpdateAsync(operId, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(int operId, IOperationMasterService service, CancellationToken ct) =>
        (await service.DeleteAsync(operId, ct)).ToNoContent();

    private static async Task<Ok<IReadOnlyList<MenuOption>>> GetMenusAsync(IOperationMasterService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetMenuOptionsAsync(ct));
}
