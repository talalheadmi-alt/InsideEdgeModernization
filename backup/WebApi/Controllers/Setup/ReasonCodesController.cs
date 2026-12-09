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

[Route("api/reason-codes")]
[Tags("Reason Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ReasonCodesController(IGenericService<ReasonCode, ReasonCodeDto, CreateReasonCodeRequest, UpdateReasonCodeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ReasonCode, PermissionLevel.View)]
    [EndpointSummary("List Reason Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ReasonCodeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{reasonCd}/{reasonCdType}")]
    [HasPermission(LegacyMenus.ReasonCode, PermissionLevel.View)]
    [EndpointSummary("Get one Reason Codes record.")]
    [ProducesResponseType<ReasonCodeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string reasonCd, string reasonCdType, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([reasonCd, reasonCdType], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ReasonCode, PermissionLevel.Update)]
    [EndpointSummary("Create a Reason Codes record.")]
    [ProducesResponseType<ReasonCodeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateReasonCodeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { reasonCd = result.Value.ReasonCd, reasonCdType = result.Value.ReasonCdType }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{reasonCd}/{reasonCdType}")]
    [HasPermission(LegacyMenus.ReasonCode, PermissionLevel.Update)]
    [EndpointSummary("Update a Reason Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ReasonCodeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string reasonCd, string reasonCdType, UpdateReasonCodeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([reasonCd, reasonCdType], request, ct));

    [HttpDelete("{reasonCd}/{reasonCdType}")]
    [HasPermission(LegacyMenus.ReasonCode, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Reason Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string reasonCd, string reasonCdType, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([reasonCd, reasonCdType], ParseRowVersion(ifMatch), ct));
}
