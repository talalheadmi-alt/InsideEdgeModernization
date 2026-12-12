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

internal sealed class CircuitInterfaceTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetCircuitInterfaceType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/circuit-interface-types")
            .WithTags("Circuit Interface Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCircuitInterfaceTypeList")
            .WithSummary("List Circuit Interface Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.CircuitInterfaceType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{connectorTypeCd}/{interfaceTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Circuit Interface Types record.")
            .RequirePermission(LegacyMenus.CircuitInterfaceType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCircuitInterfaceType")
            .WithSummary("Create a Circuit Interface Types record.")
            .RequirePermission(LegacyMenus.CircuitInterfaceType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{connectorTypeCd}/{interfaceTypeCd}", UpdateAsync)
            .WithName("UpdateCircuitInterfaceType")
            .WithSummary("Update a Circuit Interface Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.CircuitInterfaceType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CircuitInterfaceTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICircuitInterfaceTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CircuitInterfaceTypeDto>, ProblemHttpResult>> GetAsync(
        string connectorTypeCd, string interfaceTypeCd, ICircuitInterfaceTypeService service, CancellationToken ct) =>
        (await service.GetAsync([connectorTypeCd, interfaceTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CircuitInterfaceTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateCircuitInterfaceTypeRequest request, ICircuitInterfaceTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { connectorTypeCd = dto.ConnectorTypeCd, interfaceTypeCd = dto.InterfaceTypeCd });

    private static async Task<Results<Ok<CircuitInterfaceTypeDto>, ProblemHttpResult>> UpdateAsync(
        string connectorTypeCd, string interfaceTypeCd, UpdateCircuitInterfaceTypeRequest request, ICircuitInterfaceTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([connectorTypeCd, interfaceTypeCd], request, ct)).ToOk();
}
