using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Scheduling;

internal sealed class SchedActivityTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetSchedActivityType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/activity-types")
            .WithTags("Private Activity Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetSchedActivityTypeList")
            .WithSummary("List Private Activity Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.SchedActivityType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{activityType}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Private Activity Types record.")
            .RequirePermission(LegacyMenus.SchedActivityType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateSchedActivityType")
            .WithSummary("Create a Private Activity Types record.")
            .RequirePermission(LegacyMenus.SchedActivityType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{activityType}", UpdateAsync)
            .WithName("UpdateSchedActivityType")
            .WithSummary("Update a Private Activity Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.SchedActivityType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<SchedActivityTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ISchedActivityTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<SchedActivityTypeDto>, ProblemHttpResult>> GetAsync(
        string activityType, ISchedActivityTypeService service, CancellationToken ct) =>
        (await service.GetAsync([activityType], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<SchedActivityTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateSchedActivityTypeRequest request, ISchedActivityTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { activityType = dto.ActivityType });

    private static async Task<Results<Ok<SchedActivityTypeDto>, ProblemHttpResult>> UpdateAsync(
        string activityType, UpdateSchedActivityTypeRequest request, ISchedActivityTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([activityType], request, ct)).ToOk();
}
