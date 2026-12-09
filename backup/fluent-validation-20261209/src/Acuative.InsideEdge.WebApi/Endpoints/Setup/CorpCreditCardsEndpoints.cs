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

internal sealed class CorpCreditCardsEndpoints : IEndpointGroup
{
    private const string GetName = "GetCorpCreditCards";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/credit-card-types")
            .WithTags("Credit Card Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCorpCreditCardsList")
            .WithSummary("List Credit Card Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.CorpCreditCards, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{creditCardTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Credit Card Types record.")
            .RequirePermission(LegacyMenus.CorpCreditCards, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCorpCreditCards")
            .WithSummary("Create a Credit Card Types record.")
            .RequirePermission(LegacyMenus.CorpCreditCards, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{creditCardTypeCd}", UpdateAsync)
            .WithName("UpdateCorpCreditCards")
            .WithSummary("Update a Credit Card Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.CorpCreditCards, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{creditCardTypeCd}", DeleteAsync)
            .WithName("DeleteCorpCreditCards")
            .WithSummary("Deactivate a Credit Card Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.CorpCreditCards, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CorpCreditCardsDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICorpCreditCardsService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CorpCreditCardsDto>, ProblemHttpResult>> GetAsync(
        string creditCardTypeCd, ICorpCreditCardsService service, CancellationToken ct) =>
        (await service.GetAsync([creditCardTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CorpCreditCardsDto>, ProblemHttpResult>> CreateAsync(
        CreateCorpCreditCardsRequest request, ICorpCreditCardsService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { creditCardTypeCd = dto.CreditCardTypeCd });

    private static async Task<Results<Ok<CorpCreditCardsDto>, ProblemHttpResult>> UpdateAsync(
        string creditCardTypeCd, UpdateCorpCreditCardsRequest request, ICorpCreditCardsService service, CancellationToken ct) =>
        (await service.UpdateAsync([creditCardTypeCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string creditCardTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, ICorpCreditCardsService service, CancellationToken ct) =>
        (await service.DeleteAsync([creditCardTypeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
