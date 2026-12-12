using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.AutomatedReports;

internal sealed class CcRptShippedEndpoints : IEndpointGroup
{
    private const string GetName = "GetCcRptShipped";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/automated-reports/shipped")
            .WithTags("Shipped Report")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCcRptShippedList")
            .WithSummary("List Shipped Report (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.CcRptShipped, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{recordId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Shipped Report record.")
            .RequirePermission(LegacyMenus.CcRptShipped, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCcRptShipped")
            .WithSummary("Create a Shipped Report record.")
            .RequirePermission(LegacyMenus.CcRptShipped, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{recordId:int}", UpdateAsync)
            .WithName("UpdateCcRptShipped")
            .WithSummary("Update a Shipped Report record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.CcRptShipped, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{recordId:int}", DeleteAsync)
            .WithName("DeleteCcRptShipped")
            .WithSummary("Delete a Shipped Report record. Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.CcRptShipped, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CcRptShippedDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICcRptShippedService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CcRptShippedDto>, ProblemHttpResult>> GetAsync(
        int recordId, ICcRptShippedService service, CancellationToken ct) =>
        (await service.GetAsync([recordId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CcRptShippedDto>, ProblemHttpResult>> CreateAsync(
        CreateCcRptShippedRequest request, ICcRptShippedService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { recordId = dto.RecordId });

    private static async Task<Results<Ok<CcRptShippedDto>, ProblemHttpResult>> UpdateAsync(
        int recordId, UpdateCcRptShippedRequest request, ICcRptShippedService service, CancellationToken ct) =>
        (await service.UpdateAsync([recordId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int recordId, [FromHeader(Name = "If-Match")] string? ifMatch, ICcRptShippedService service, CancellationToken ct) =>
        (await service.DeleteAsync([recordId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
