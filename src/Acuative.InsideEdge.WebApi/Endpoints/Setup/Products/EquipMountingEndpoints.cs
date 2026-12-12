using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Products;

internal sealed class EquipMountingEndpoints : IEndpointGroup
{
    private const string GetName = "GetEquipMounting";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/equipment-mountings")
            .WithTags("Equipment Mounting")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetEquipMountingList")
            .WithSummary("List Equipment Mounting (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.EquipMounting, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{equipMountingCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Equipment Mounting record.")
            .RequirePermission(LegacyMenus.EquipMounting, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateEquipMounting")
            .WithSummary("Create a Equipment Mounting record.")
            .RequirePermission(LegacyMenus.EquipMounting, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{equipMountingCd}", UpdateAsync)
            .WithName("UpdateEquipMounting")
            .WithSummary("Update a Equipment Mounting record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.EquipMounting, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<EquipMountingDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IEquipMountingService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<EquipMountingDto>, ProblemHttpResult>> GetAsync(
        string equipMountingCd, IEquipMountingService service, CancellationToken ct) =>
        (await service.GetAsync([equipMountingCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<EquipMountingDto>, ProblemHttpResult>> CreateAsync(
        CreateEquipMountingRequest request, IEquipMountingService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { equipMountingCd = dto.EquipMountingCd });

    private static async Task<Results<Ok<EquipMountingDto>, ProblemHttpResult>> UpdateAsync(
        string equipMountingCd, UpdateEquipMountingRequest request, IEquipMountingService service, CancellationToken ct) =>
        (await service.UpdateAsync([equipMountingCd], request, ct)).ToOk();
}
