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

internal sealed class CarrierEndpoints : IEndpointGroup
{
    private const string GetName = "GetCarrier";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/carriers")
            .WithTags("Carriers")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCarrierList")
            .WithSummary("List Carriers (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Carrier, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{carrierId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Carriers record.")
            .RequirePermission(LegacyMenus.Carrier, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCarrier")
            .WithSummary("Create a Carriers record.")
            .RequirePermission(LegacyMenus.Carrier, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{carrierId:int}", UpdateAsync)
            .WithName("UpdateCarrier")
            .WithSummary("Update a Carriers record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Carrier, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CarrierDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICarrierService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CarrierDto>, ProblemHttpResult>> GetAsync(
        int carrierId, ICarrierService service, CancellationToken ct) =>
        (await service.GetAsync([carrierId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CarrierDto>, ProblemHttpResult>> CreateAsync(
        CreateCarrierRequest request, ICarrierService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { carrierId = dto.CarrierId });

    private static async Task<Results<Ok<CarrierDto>, ProblemHttpResult>> UpdateAsync(
        int carrierId, UpdateCarrierRequest request, ICarrierService service, CancellationToken ct) =>
        (await service.UpdateAsync([carrierId], request, ct)).ToOk();
}
