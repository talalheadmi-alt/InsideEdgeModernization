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

[Route("api/product-types")]
[Tags("Product Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ProductTypesController(IGenericService<ProdType, ProdTypeDto, CreateProdTypeRequest, UpdateProdTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ProdType, PermissionLevel.View)]
    [EndpointSummary("List Product Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ProdTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{prodTypeCd}/{clientOwnedInd}")]
    [HasPermission(LegacyMenus.ProdType, PermissionLevel.View)]
    [EndpointSummary("Get one Product Types record.")]
    [ProducesResponseType<ProdTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string prodTypeCd, string clientOwnedInd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([prodTypeCd, clientOwnedInd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ProdType, PermissionLevel.Update)]
    [EndpointSummary("Create a Product Types record.")]
    [ProducesResponseType<ProdTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateProdTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { prodTypeCd = result.Value.ProdTypeCd, clientOwnedInd = result.Value.ClientOwnedInd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{prodTypeCd}/{clientOwnedInd}")]
    [HasPermission(LegacyMenus.ProdType, PermissionLevel.Update)]
    [EndpointSummary("Update a Product Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ProdTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string prodTypeCd, string clientOwnedInd, UpdateProdTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([prodTypeCd, clientOwnedInd], request, ct));

    [HttpDelete("{prodTypeCd}/{clientOwnedInd}")]
    [HasPermission(LegacyMenus.ProdType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Product Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string prodTypeCd, string clientOwnedInd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([prodTypeCd, clientOwnedInd], ParseRowVersion(ifMatch), ct));
}
