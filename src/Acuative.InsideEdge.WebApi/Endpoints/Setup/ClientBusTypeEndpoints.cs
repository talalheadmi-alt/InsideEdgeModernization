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

internal sealed class ClientBusTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetClientBusType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/client-business-types")
            .WithTags("Client Business Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetClientBusTypeList")
            .WithSummary("List Client Business Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ClientBusType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{busTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Client Business Types record.")
            .RequirePermission(LegacyMenus.ClientBusType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateClientBusType")
            .WithSummary("Create a Client Business Types record.")
            .RequirePermission(LegacyMenus.ClientBusType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{busTypeCd}", UpdateAsync)
            .WithName("UpdateClientBusType")
            .WithSummary("Update a Client Business Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ClientBusType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{busTypeCd}", DeleteAsync)
            .WithName("DeleteClientBusType")
            .WithSummary("Deactivate a Client Business Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.ClientBusType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ClientBusTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IClientBusTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ClientBusTypeDto>, ProblemHttpResult>> GetAsync(
        string busTypeCd, IClientBusTypeService service, CancellationToken ct) =>
        (await service.GetAsync([busTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ClientBusTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateClientBusTypeRequest request, IClientBusTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { busTypeCd = dto.BusTypeCd });

    private static async Task<Results<Ok<ClientBusTypeDto>, ProblemHttpResult>> UpdateAsync(
        string busTypeCd, UpdateClientBusTypeRequest request, IClientBusTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([busTypeCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string busTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, IClientBusTypeService service, CancellationToken ct) =>
        (await service.DeleteAsync([busTypeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
