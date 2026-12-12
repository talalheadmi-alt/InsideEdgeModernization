using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Vendors;

internal sealed class VndrTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetVndrType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/vendor-types")
            .WithTags("Vendor Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetVndrTypeList")
            .WithSummary("List Vendor Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.VndrType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{vndrTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Vendor Types record.")
            .RequirePermission(LegacyMenus.VndrType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateVndrType")
            .WithSummary("Create a Vendor Types record.")
            .RequirePermission(LegacyMenus.VndrType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{vndrTypeCd}", UpdateAsync)
            .WithName("UpdateVndrType")
            .WithSummary("Update a Vendor Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.VndrType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<VndrTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IVndrTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<VndrTypeDto>, ProblemHttpResult>> GetAsync(
        string vndrTypeCd, IVndrTypeService service, CancellationToken ct) =>
        (await service.GetAsync([vndrTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<VndrTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateVndrTypeRequest request, IVndrTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { vndrTypeCd = dto.VndrTypeCd });

    private static async Task<Results<Ok<VndrTypeDto>, ProblemHttpResult>> UpdateAsync(
        string vndrTypeCd, UpdateVndrTypeRequest request, IVndrTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([vndrTypeCd], request, ct)).ToOk();
}
