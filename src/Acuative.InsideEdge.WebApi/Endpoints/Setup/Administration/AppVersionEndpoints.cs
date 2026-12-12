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

internal sealed class AppVersionEndpoints : IEndpointGroup
{
    private const string GetName = "GetAppVersion";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/versions")
            .WithTags("Versions")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetAppVersionList")
            .WithSummary("List Versions (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.AppVersion, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{versionNum}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Versions record.")
            .RequirePermission(LegacyMenus.AppVersion, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateAppVersion")
            .WithSummary("Create a Versions record.")
            .RequirePermission(LegacyMenus.AppVersion, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{versionNum}", UpdateAsync)
            .WithName("UpdateAppVersion")
            .WithSummary("Update a Versions record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.AppVersion, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<AppVersionDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IAppVersionService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<AppVersionDto>, ProblemHttpResult>> GetAsync(
        string versionNum, IAppVersionService service, CancellationToken ct) =>
        (await service.GetAsync([versionNum], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<AppVersionDto>, ProblemHttpResult>> CreateAsync(
        CreateAppVersionRequest request, IAppVersionService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { versionNum = dto.VersionNum });

    private static async Task<Results<Ok<AppVersionDto>, ProblemHttpResult>> UpdateAsync(
        string versionNum, UpdateAppVersionRequest request, IAppVersionService service, CancellationToken ct) =>
        (await service.UpdateAsync([versionNum], request, ct)).ToOk();
}
