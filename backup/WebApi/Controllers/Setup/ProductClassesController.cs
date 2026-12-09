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

[Route("api/product-classes")]
[Tags("Product Class Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ProductClassesController(IGenericService<ProdClass, ProdClassDto, CreateProdClassRequest, UpdateProdClassRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ProdClass, PermissionLevel.View)]
    [EndpointSummary("List Product Class Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ProdClassDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{prodClassCd}")]
    [HasPermission(LegacyMenus.ProdClass, PermissionLevel.View)]
    [EndpointSummary("Get one Product Class Codes record.")]
    [ProducesResponseType<ProdClassDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string prodClassCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([prodClassCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ProdClass, PermissionLevel.Update)]
    [EndpointSummary("Create a Product Class Codes record.")]
    [ProducesResponseType<ProdClassDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateProdClassRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { prodClassCd = result.Value.ProdClassCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{prodClassCd}")]
    [HasPermission(LegacyMenus.ProdClass, PermissionLevel.Update)]
    [EndpointSummary("Update a Product Class Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ProdClassDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string prodClassCd, UpdateProdClassRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([prodClassCd], request, ct));

    [HttpDelete("{prodClassCd}")]
    [HasPermission(LegacyMenus.ProdClass, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Product Class Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string prodClassCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([prodClassCd], ParseRowVersion(ifMatch), ct));
}
