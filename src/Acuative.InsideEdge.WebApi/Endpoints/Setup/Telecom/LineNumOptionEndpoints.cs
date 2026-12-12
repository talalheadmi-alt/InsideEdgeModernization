using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using Acuative.InsideEdge.Application.Setup.Telecom.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Telecom;

internal sealed class LineNumOptionEndpoints : IEndpointGroup
{
    private const string GetName = "GetLineNumOption";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/line-number-options")
            .WithTags("Line Number Options")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetLineNumOptionList")
            .WithSummary("List Line Number Options (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.LineNumOption, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{lineNumOptionCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Line Number Options record.")
            .RequirePermission(LegacyMenus.LineNumOption, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateLineNumOption")
            .WithSummary("Create a Line Number Options record.")
            .RequirePermission(LegacyMenus.LineNumOption, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{lineNumOptionCd}", UpdateAsync)
            .WithName("UpdateLineNumOption")
            .WithSummary("Update a Line Number Options record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.LineNumOption, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<LineNumOptionDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ILineNumOptionService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<LineNumOptionDto>, ProblemHttpResult>> GetAsync(
        string lineNumOptionCd, ILineNumOptionService service, CancellationToken ct) =>
        (await service.GetAsync([lineNumOptionCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<LineNumOptionDto>, ProblemHttpResult>> CreateAsync(
        CreateLineNumOptionRequest request, ILineNumOptionService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { lineNumOptionCd = dto.LineNumOptionCd });

    private static async Task<Results<Ok<LineNumOptionDto>, ProblemHttpResult>> UpdateAsync(
        string lineNumOptionCd, UpdateLineNumOptionRequest request, ILineNumOptionService service, CancellationToken ct) =>
        (await service.UpdateAsync([lineNumOptionCd], request, ct)).ToOk();
}
