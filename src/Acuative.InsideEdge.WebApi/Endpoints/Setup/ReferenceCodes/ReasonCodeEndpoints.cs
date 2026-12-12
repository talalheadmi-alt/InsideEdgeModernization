using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.ReferenceCodes;

internal sealed class ReasonCodeEndpoints : IEndpointGroup
{
    private const string GetName = "GetReasonCode";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reason-codes")
            .WithTags("Reason Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetReasonCodeList")
            .WithSummary("List Reason Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ReasonCode, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{reasonCd}/{reasonCdType}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Reason Codes record.")
            .RequirePermission(LegacyMenus.ReasonCode, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateReasonCode")
            .WithSummary("Create a Reason Codes record.")
            .RequirePermission(LegacyMenus.ReasonCode, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{reasonCd}/{reasonCdType}", UpdateAsync)
            .WithName("UpdateReasonCode")
            .WithSummary("Update a Reason Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ReasonCode, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ReasonCodeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IReasonCodeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ReasonCodeDto>, ProblemHttpResult>> GetAsync(
        string reasonCd, string reasonCdType, IReasonCodeService service, CancellationToken ct) =>
        (await service.GetAsync([reasonCd, reasonCdType], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ReasonCodeDto>, ProblemHttpResult>> CreateAsync(
        CreateReasonCodeRequest request, IReasonCodeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { reasonCd = dto.ReasonCd, reasonCdType = dto.ReasonCdType });

    private static async Task<Results<Ok<ReasonCodeDto>, ProblemHttpResult>> UpdateAsync(
        string reasonCd, string reasonCdType, UpdateReasonCodeRequest request, IReasonCodeService service, CancellationToken ct) =>
        (await service.UpdateAsync([reasonCd, reasonCdType], request, ct)).ToOk();
}
