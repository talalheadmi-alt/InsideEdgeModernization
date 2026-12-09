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

[Route("api/line-number-options")]
[Tags("Line Number Options")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class LineNumberOptionsController(IGenericService<LineNumOption, LineNumOptionDto, CreateLineNumOptionRequest, UpdateLineNumOptionRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.LineNumOption, PermissionLevel.View)]
    [EndpointSummary("List Line Number Options (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<LineNumOptionDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{lineNumOptionCd}")]
    [HasPermission(LegacyMenus.LineNumOption, PermissionLevel.View)]
    [EndpointSummary("Get one Line Number Options record.")]
    [ProducesResponseType<LineNumOptionDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string lineNumOptionCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([lineNumOptionCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.LineNumOption, PermissionLevel.Update)]
    [EndpointSummary("Create a Line Number Options record.")]
    [ProducesResponseType<LineNumOptionDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateLineNumOptionRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { lineNumOptionCd = result.Value.LineNumOptionCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{lineNumOptionCd}")]
    [HasPermission(LegacyMenus.LineNumOption, PermissionLevel.Update)]
    [EndpointSummary("Update a Line Number Options record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<LineNumOptionDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string lineNumOptionCd, UpdateLineNumOptionRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([lineNumOptionCd], request, ct));
}
