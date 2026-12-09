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

internal sealed class ClientBillingFreqEndpoints : IEndpointGroup
{
    private const string GetName = "GetClientBillingFreq";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/client-billing-frequencies")
            .WithTags("Client Billing Frequency")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetClientBillingFreqList")
            .WithSummary("List Client Billing Frequency (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ClientBillingFreq, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{billingFreq}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Client Billing Frequency record.")
            .RequirePermission(LegacyMenus.ClientBillingFreq, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateClientBillingFreq")
            .WithSummary("Create a Client Billing Frequency record.")
            .RequirePermission(LegacyMenus.ClientBillingFreq, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{billingFreq}", UpdateAsync)
            .WithName("UpdateClientBillingFreq")
            .WithSummary("Update a Client Billing Frequency record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ClientBillingFreq, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{billingFreq}", DeleteAsync)
            .WithName("DeleteClientBillingFreq")
            .WithSummary("Deactivate a Client Billing Frequency record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.ClientBillingFreq, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ClientBillingFreqDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IClientBillingFreqService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ClientBillingFreqDto>, ProblemHttpResult>> GetAsync(
        string billingFreq, IClientBillingFreqService service, CancellationToken ct) =>
        (await service.GetAsync([billingFreq], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ClientBillingFreqDto>, ProblemHttpResult>> CreateAsync(
        CreateClientBillingFreqRequest request, IClientBillingFreqService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { billingFreq = dto.BillingFreq });

    private static async Task<Results<Ok<ClientBillingFreqDto>, ProblemHttpResult>> UpdateAsync(
        string billingFreq, UpdateClientBillingFreqRequest request, IClientBillingFreqService service, CancellationToken ct) =>
        (await service.UpdateAsync([billingFreq], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string billingFreq, [FromHeader(Name = "If-Match")] string? ifMatch, IClientBillingFreqService service, CancellationToken ct) =>
        (await service.DeleteAsync([billingFreq], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
