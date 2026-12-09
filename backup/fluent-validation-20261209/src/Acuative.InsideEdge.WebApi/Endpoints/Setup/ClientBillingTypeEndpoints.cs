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

internal sealed class ClientBillingTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetClientBillingType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/client-billing-types")
            .WithTags("Client Billing Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetClientBillingTypeList")
            .WithSummary("List Client Billing Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ClientBillingType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{billingTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Client Billing Types record.")
            .RequirePermission(LegacyMenus.ClientBillingType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateClientBillingType")
            .WithSummary("Create a Client Billing Types record.")
            .RequirePermission(LegacyMenus.ClientBillingType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{billingTypeCd}", UpdateAsync)
            .WithName("UpdateClientBillingType")
            .WithSummary("Update a Client Billing Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ClientBillingType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{billingTypeCd}", DeleteAsync)
            .WithName("DeleteClientBillingType")
            .WithSummary("Deactivate a Client Billing Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.ClientBillingType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ClientBillingTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IClientBillingTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ClientBillingTypeDto>, ProblemHttpResult>> GetAsync(
        string billingTypeCd, IClientBillingTypeService service, CancellationToken ct) =>
        (await service.GetAsync([billingTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ClientBillingTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateClientBillingTypeRequest request, IClientBillingTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { billingTypeCd = dto.BillingTypeCd });

    private static async Task<Results<Ok<ClientBillingTypeDto>, ProblemHttpResult>> UpdateAsync(
        string billingTypeCd, UpdateClientBillingTypeRequest request, IClientBillingTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([billingTypeCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string billingTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, IClientBillingTypeService service, CancellationToken ct) =>
        (await service.DeleteAsync([billingTypeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
