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

internal sealed class ConfirmedApptmtEndpoints : IEndpointGroup
{
    private const string GetName = "GetConfirmedApptmt";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/appointment-types")
            .WithTags("Appointment Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetConfirmedApptmtList")
            .WithSummary("List Appointment Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ConfirmedApptmt, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{confirmedApptmtInd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Appointment Types record.")
            .RequirePermission(LegacyMenus.ConfirmedApptmt, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateConfirmedApptmt")
            .WithSummary("Create a Appointment Types record.")
            .RequirePermission(LegacyMenus.ConfirmedApptmt, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{confirmedApptmtInd}", UpdateAsync)
            .WithName("UpdateConfirmedApptmt")
            .WithSummary("Update a Appointment Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ConfirmedApptmt, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{confirmedApptmtInd}", DeleteAsync)
            .WithName("DeleteConfirmedApptmt")
            .WithSummary("Deactivate a Appointment Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.ConfirmedApptmt, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ConfirmedApptmtDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IConfirmedApptmtService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ConfirmedApptmtDto>, ProblemHttpResult>> GetAsync(
        string confirmedApptmtInd, IConfirmedApptmtService service, CancellationToken ct) =>
        (await service.GetAsync([confirmedApptmtInd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ConfirmedApptmtDto>, ProblemHttpResult>> CreateAsync(
        CreateConfirmedApptmtRequest request, IConfirmedApptmtService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { confirmedApptmtInd = dto.ConfirmedApptmtInd });

    private static async Task<Results<Ok<ConfirmedApptmtDto>, ProblemHttpResult>> UpdateAsync(
        string confirmedApptmtInd, UpdateConfirmedApptmtRequest request, IConfirmedApptmtService service, CancellationToken ct) =>
        (await service.UpdateAsync([confirmedApptmtInd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string confirmedApptmtInd, [FromHeader(Name = "If-Match")] string? ifMatch, IConfirmedApptmtService service, CancellationToken ct) =>
        (await service.DeleteAsync([confirmedApptmtInd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
