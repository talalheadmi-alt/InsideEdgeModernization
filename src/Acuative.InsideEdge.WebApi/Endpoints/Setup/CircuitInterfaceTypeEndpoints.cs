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

        group.MapDelete("{connectorTypeCd}/{interfaceTypeCd}", DeleteAsync)
            .WithName("DeleteCircuitInterfaceType")
            .WithSummary("Deactivate a Circuit Interface Types record (active flag set to N). Send its rowVersion in If-Match.")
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

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string connectorTypeCd, string interfaceTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, ICircuitInterfaceTypeService service, CancellationToken ct) =>
        (await service.DeleteAsync([connectorTypeCd, interfaceTypeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
