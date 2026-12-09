using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Application.Setup.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup;

internal sealed class StateEndpoints : IEndpointGroup
{
    private const string GetName = "GetState";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/states")
            .WithTags("State Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetStateList")
            .WithSummary("List State Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.State, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{stateCode}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one State Codes record.")
            .RequirePermission(LegacyMenus.State, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateState")
            .WithSummary("Create a State Codes record.")
            .RequirePermission(LegacyMenus.State, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{stateCode}", UpdateAsync)
            .WithName("UpdateState")
            .WithSummary("Update a State Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.State, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{stateCode}", DeleteAsync)
            .WithName("DeleteState")
            .WithSummary("Deactivate a State Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.State, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<StateDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IStateService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<StateDto>, ProblemHttpResult>> GetAsync(
        string stateCode, IStateService service, CancellationToken ct) =>
        (await service.GetAsync([stateCode], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<StateDto>, ProblemHttpResult>> CreateAsync(
        CreateStateRequest request, IStateService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { stateCode = dto.StateCode });

    private static async Task<Results<Ok<StateDto>, ProblemHttpResult>> UpdateAsync(
        string stateCode, UpdateStateRequest request, IStateService service, CancellationToken ct) =>
        (await service.UpdateAsync([stateCode], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string stateCode, [FromHeader(Name = "If-Match")] string? ifMatch, IStateService service, CancellationToken ct) =>
        (await service.DeleteAsync([stateCode], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
