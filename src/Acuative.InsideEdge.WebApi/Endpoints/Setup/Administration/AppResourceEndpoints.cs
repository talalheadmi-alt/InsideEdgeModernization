using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.Application.Setup.Administration.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Administration;

internal sealed class AppResourceEndpoints : IEndpointGroup
{
    private const string GetName = "GetAppResource";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/app-resources")
            .WithTags("Application Resources")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetAppResourceList")
            .WithSummary("List Application Resources (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.AppResource, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{resourceId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Application Resources record.")
            .RequirePermission(LegacyMenus.AppResource, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateAppResource")
            .WithSummary("Create a Application Resources record.")
            .RequirePermission(LegacyMenus.AppResource, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{resourceId:int}", UpdateAsync)
            .WithName("UpdateAppResource")
            .WithSummary("Update a Application Resources record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.AppResource, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<AppResourceDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IAppResourceService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<AppResourceDto>, ProblemHttpResult>> GetAsync(
        int resourceId, IAppResourceService service, CancellationToken ct) =>
        (await service.GetAsync([resourceId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<AppResourceDto>, ProblemHttpResult>> CreateAsync(
        CreateAppResourceRequest request, IAppResourceService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { resourceId = dto.ResourceId });

    private static async Task<Results<Ok<AppResourceDto>, ProblemHttpResult>> UpdateAsync(
        int resourceId, UpdateAppResourceRequest request, IAppResourceService service, CancellationToken ct) =>
        (await service.UpdateAsync([resourceId], request, ct)).ToOk();
}
