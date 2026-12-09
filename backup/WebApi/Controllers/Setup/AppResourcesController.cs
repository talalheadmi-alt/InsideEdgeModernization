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

[Route("api/app-resources")]
[Tags("Application Resources")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class AppResourcesController(IGenericService<AppResource, AppResourceDto, CreateAppResourceRequest, UpdateAppResourceRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.AppResource, PermissionLevel.View)]
    [EndpointSummary("List Application Resources (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<AppResourceDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{resourceId:int}")]
    [HasPermission(LegacyMenus.AppResource, PermissionLevel.View)]
    [EndpointSummary("Get one Application Resources record.")]
    [ProducesResponseType<AppResourceDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(int resourceId, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([resourceId], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.AppResource, PermissionLevel.Update)]
    [EndpointSummary("Create a Application Resources record.")]
    [ProducesResponseType<AppResourceDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateAppResourceRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { resourceId = result.Value.ResourceId }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{resourceId:int}")]
    [HasPermission(LegacyMenus.AppResource, PermissionLevel.Update)]
    [EndpointSummary("Update a Application Resources record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<AppResourceDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(int resourceId, UpdateAppResourceRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([resourceId], request, ct));
}
