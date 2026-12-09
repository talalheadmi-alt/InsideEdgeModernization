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

[Route("api/versions")]
[Tags("Versions")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class VersionsController(IGenericService<AppVersion, AppVersionDto, CreateAppVersionRequest, UpdateAppVersionRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.AppVersion, PermissionLevel.View)]
    [EndpointSummary("List Versions (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<AppVersionDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{versionNum}")]
    [HasPermission(LegacyMenus.AppVersion, PermissionLevel.View)]
    [EndpointSummary("Get one Versions record.")]
    [ProducesResponseType<AppVersionDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string versionNum, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([versionNum], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.AppVersion, PermissionLevel.Update)]
    [EndpointSummary("Create a Versions record.")]
    [ProducesResponseType<AppVersionDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateAppVersionRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { versionNum = result.Value.VersionNum }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{versionNum}")]
    [HasPermission(LegacyMenus.AppVersion, PermissionLevel.Update)]
    [EndpointSummary("Update a Versions record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<AppVersionDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string versionNum, UpdateAppVersionRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([versionNum], request, ct));
}
