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

[Route("api/packages")]
[Tags("Packages")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class PackagesController(IGenericService<Package, PackageDto, CreatePackageRequest, UpdatePackageRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.Package, PermissionLevel.View)]
    [EndpointSummary("List Packages (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<PackageDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{packageCd}")]
    [HasPermission(LegacyMenus.Package, PermissionLevel.View)]
    [EndpointSummary("Get one Packages record.")]
    [ProducesResponseType<PackageDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string packageCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([packageCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.Package, PermissionLevel.Update)]
    [EndpointSummary("Create a Packages record.")]
    [ProducesResponseType<PackageDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreatePackageRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { packageCd = result.Value.PackageCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{packageCd}")]
    [HasPermission(LegacyMenus.Package, PermissionLevel.Update)]
    [EndpointSummary("Update a Packages record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<PackageDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string packageCd, UpdatePackageRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([packageCd], request, ct));

    [HttpDelete("{packageCd}")]
    [HasPermission(LegacyMenus.Package, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Packages record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string packageCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([packageCd], ParseRowVersion(ifMatch), ct));
}
