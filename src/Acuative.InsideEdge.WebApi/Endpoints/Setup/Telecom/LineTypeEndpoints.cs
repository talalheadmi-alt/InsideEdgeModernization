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

internal sealed class LineTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetLineType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/line-types")
            .WithTags("Line Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetLineTypeList")
            .WithSummary("List Line Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.LineType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{lineTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Line Types record.")
            .RequirePermission(LegacyMenus.LineType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateLineType")
            .WithSummary("Create a Line Types record.")
            .RequirePermission(LegacyMenus.LineType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{lineTypeCd}", UpdateAsync)
            .WithName("UpdateLineType")
            .WithSummary("Update a Line Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.LineType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<LineTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ILineTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<LineTypeDto>, ProblemHttpResult>> GetAsync(
        string lineTypeCd, ILineTypeService service, CancellationToken ct) =>
        (await service.GetAsync([lineTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<LineTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateLineTypeRequest request, ILineTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { lineTypeCd = dto.LineTypeCd });

    private static async Task<Results<Ok<LineTypeDto>, ProblemHttpResult>> UpdateAsync(
        string lineTypeCd, UpdateLineTypeRequest request, ILineTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([lineTypeCd], request, ct)).ToOk();
}
