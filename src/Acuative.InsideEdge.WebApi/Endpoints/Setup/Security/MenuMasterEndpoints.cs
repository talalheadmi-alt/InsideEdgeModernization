using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Security;

/// <summary>Menu Master (legacy menu "Menu Master"): the menu items (dbo.menu) and their own operation. Hand-written endpoints.</summary>
internal sealed class MenuMasterEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.MenuMaster;
    private const string GetName = "GetMenuMasterMenu";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/menus")
            .WithTags("Menu Master")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetPageAsync)
            .WithName("GetMenuMasterMenus")
            .WithSummary("A page of the menu items ordered by name, with their parent names (?search=&page=&pageSize=).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("{menuId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("One menu item.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateMenuMasterMenu")
            .WithSummary("Create a menu item, its own operation and None for every role.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem();

        group.MapPut("{menuId:int}", UpdateAsync)
            .WithName("UpdateMenuMasterMenu")
            .WithSummary("Update a menu item (its operation is renamed with it). Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{menuId:int}", DeleteAsync)
            .WithName("DeleteMenuMasterMenu")
            .WithSummary("Delete a menu item without sub-menus, with its operations and their permissions.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("lookups/parents", GetParentsAsync)
            .WithName("GetMenuMasterParents")
            .WithSummary("Every menu item ordered by name (the Parent Name list).")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Ok<PagedResult<MenuMasterDto>>> GetPageAsync(
        string? search, int? page, int? pageSize, IMenuMasterService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetPageAsync(new PageRequest { Page = page ?? 1, PageSize = pageSize ?? PageRequest.DefaultPageSize, Search = search }, ct));

    private static async Task<Results<Ok<MenuMasterDto>, ProblemHttpResult>> GetAsync(int menuId, IMenuMasterService service, CancellationToken ct) =>
        (await service.GetAsync(menuId, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<MenuMasterDto>, ProblemHttpResult>> CreateAsync(
        CreateMenuRequest request, IMenuMasterService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { menuId = dto.MenuId });

    private static async Task<Results<Ok<MenuMasterDto>, ProblemHttpResult>> UpdateAsync(
        int menuId, UpdateMenuRequest request, IMenuMasterService service, CancellationToken ct) =>
        (await service.UpdateAsync(menuId, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(int menuId, IMenuMasterService service, CancellationToken ct) =>
        (await service.DeleteAsync(menuId, ct)).ToNoContent();

    private static async Task<Ok<IReadOnlyList<MenuOption>>> GetParentsAsync(IMenuMasterService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetParentOptionsAsync(ct));
}
