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

[Route("api/line-types")]
[Tags("Line Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class LineTypesController(IGenericService<LineType, LineTypeDto, CreateLineTypeRequest, UpdateLineTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.LineType, PermissionLevel.View)]
    [EndpointSummary("List Line Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<LineTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{lineTypeCd}")]
    [HasPermission(LegacyMenus.LineType, PermissionLevel.View)]
    [EndpointSummary("Get one Line Types record.")]
    [ProducesResponseType<LineTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string lineTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([lineTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.LineType, PermissionLevel.Update)]
    [EndpointSummary("Create a Line Types record.")]
    [ProducesResponseType<LineTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateLineTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { lineTypeCd = result.Value.LineTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{lineTypeCd}")]
    [HasPermission(LegacyMenus.LineType, PermissionLevel.Update)]
    [EndpointSummary("Update a Line Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<LineTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string lineTypeCd, UpdateLineTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([lineTypeCd], request, ct));
}
