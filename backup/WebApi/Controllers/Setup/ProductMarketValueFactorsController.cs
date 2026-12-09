using InsideEdge.Application.Common.Services;
using InsideEdge.Application.Identity;
using InsideEdge.Application.Setup.Contracts;
using InsideEdge.Domain.Identity;
using InsideEdge.Domain.Setup;
using InsideEdge.SharedKernel.Paging;
using InsideEdge.WebApi.Authorization;
using InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace InsideEdge.WebApi.Controllers.Setup;

[Route("api/product-market-value-factors")]
[Tags("Product Market Value Factor")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ProductMarketValueFactorsController(IGenericService<ProdMktValFactor, ProdMktValFactorDto, CreateProdMktValFactorRequest, UpdateProdMktValFactorRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ProdMktValFactor, PermissionLevel.View)]
    [EndpointSummary("List Product Market Value Factor (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ProdMktValFactorDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{termYear:int}")]
    [HasPermission(LegacyMenus.ProdMktValFactor, PermissionLevel.View)]
    [EndpointSummary("Get one Product Market Value Factor record.")]
    [ProducesResponseType<ProdMktValFactorDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(short termYear, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([termYear], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ProdMktValFactor, PermissionLevel.Update)]
    [EndpointSummary("Create a Product Market Value Factor record.")]
    [ProducesResponseType<ProdMktValFactorDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateProdMktValFactorRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { termYear = result.Value.TermYear }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{termYear:int}")]
    [HasPermission(LegacyMenus.ProdMktValFactor, PermissionLevel.Update)]
    [EndpointSummary("Update a Product Market Value Factor record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ProdMktValFactorDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(short termYear, UpdateProdMktValFactorRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([termYear], request, ct));

    [HttpDelete("{termYear:int}")]
    [HasPermission(LegacyMenus.ProdMktValFactor, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Product Market Value Factor record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(short termYear, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([termYear], ParseRowVersion(ifMatch), ct));
}
