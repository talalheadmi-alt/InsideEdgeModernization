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

internal sealed class ProdMktValFactorEndpoints : IEndpointGroup
{
    private const string GetName = "GetProdMktValFactor";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/product-market-value-factors")
            .WithTags("Product Market Value Factor")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetProdMktValFactorList")
            .WithSummary("List Product Market Value Factor (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ProdMktValFactor, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{termYear:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Product Market Value Factor record.")
            .RequirePermission(LegacyMenus.ProdMktValFactor, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateProdMktValFactor")
            .WithSummary("Create a Product Market Value Factor record.")
            .RequirePermission(LegacyMenus.ProdMktValFactor, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{termYear:int}", UpdateAsync)
            .WithName("UpdateProdMktValFactor")
            .WithSummary("Update a Product Market Value Factor record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ProdMktValFactor, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{termYear:int}", DeleteAsync)
            .WithName("DeleteProdMktValFactor")
            .WithSummary("Deactivate a Product Market Value Factor record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.ProdMktValFactor, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ProdMktValFactorDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IProdMktValFactorService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ProdMktValFactorDto>, ProblemHttpResult>> GetAsync(
        short termYear, IProdMktValFactorService service, CancellationToken ct) =>
        (await service.GetAsync([termYear], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ProdMktValFactorDto>, ProblemHttpResult>> CreateAsync(
        CreateProdMktValFactorRequest request, IProdMktValFactorService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { termYear = dto.TermYear });

    private static async Task<Results<Ok<ProdMktValFactorDto>, ProblemHttpResult>> UpdateAsync(
        short termYear, UpdateProdMktValFactorRequest request, IProdMktValFactorService service, CancellationToken ct) =>
        (await service.UpdateAsync([termYear], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        short termYear, [FromHeader(Name = "If-Match")] string? ifMatch, IProdMktValFactorService service, CancellationToken ct) =>
        (await service.DeleteAsync([termYear], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
