using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Application.Setup.Clients.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Clients;

internal sealed class TermsOfBillingEndpoints : IEndpointGroup
{
    private const string GetName = "GetTermsOfBilling";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/billing-terms")
            .WithTags("Billing Terms")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetTermsOfBillingList")
            .WithSummary("List Billing Terms (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.TermsOfBilling, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{termsCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Billing Terms record.")
            .RequirePermission(LegacyMenus.TermsOfBilling, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateTermsOfBilling")
            .WithSummary("Create a Billing Terms record.")
            .RequirePermission(LegacyMenus.TermsOfBilling, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{termsCd}", UpdateAsync)
            .WithName("UpdateTermsOfBilling")
            .WithSummary("Update a Billing Terms record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.TermsOfBilling, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<TermsOfBillingDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ITermsOfBillingService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<TermsOfBillingDto>, ProblemHttpResult>> GetAsync(
        string termsCd, ITermsOfBillingService service, CancellationToken ct) =>
        (await service.GetAsync([termsCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<TermsOfBillingDto>, ProblemHttpResult>> CreateAsync(
        CreateTermsOfBillingRequest request, ITermsOfBillingService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { termsCd = dto.TermsCd });

    private static async Task<Results<Ok<TermsOfBillingDto>, ProblemHttpResult>> UpdateAsync(
        string termsCd, UpdateTermsOfBillingRequest request, ITermsOfBillingService service, CancellationToken ct) =>
        (await service.UpdateAsync([termsCd], request, ct)).ToOk();
}
