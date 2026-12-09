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

internal sealed class OfficeEndpoints : IEndpointGroup
{
    private const string GetName = "GetOffice";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/offices")
            .WithTags("Office Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetOfficeList")
            .WithSummary("List Office Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Office, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{officeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Office Codes record.")
            .RequirePermission(LegacyMenus.Office, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateOffice")
            .WithSummary("Create a Office Codes record.")
            .RequirePermission(LegacyMenus.Office, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{officeCd}", UpdateAsync)
            .WithName("UpdateOffice")
            .WithSummary("Update a Office Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Office, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{officeCd}", DeleteAsync)
            .WithName("DeleteOffice")
            .WithSummary("Deactivate a Office Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.Office, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<OfficeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IOfficeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<OfficeDto>, ProblemHttpResult>> GetAsync(
        string officeCd, IOfficeService service, CancellationToken ct) =>
        (await service.GetAsync([officeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<OfficeDto>, ProblemHttpResult>> CreateAsync(
        CreateOfficeRequest request, IOfficeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { officeCd = dto.OfficeCd });

    private static async Task<Results<Ok<OfficeDto>, ProblemHttpResult>> UpdateAsync(
        string officeCd, UpdateOfficeRequest request, IOfficeService service, CancellationToken ct) =>
        (await service.UpdateAsync([officeCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string officeCd, [FromHeader(Name = "If-Match")] string? ifMatch, IOfficeService service, CancellationToken ct) =>
        (await service.DeleteAsync([officeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
