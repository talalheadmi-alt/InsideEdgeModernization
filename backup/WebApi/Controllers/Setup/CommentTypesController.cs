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

[Route("api/comment-types")]
[Tags("Comment Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class CommentTypesController(IGenericService<CommentType, CommentTypeDto, CreateCommentTypeRequest, UpdateCommentTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.CommentType, PermissionLevel.View)]
    [EndpointSummary("List Comment Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<CommentTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{commentTypeCd}")]
    [HasPermission(LegacyMenus.CommentType, PermissionLevel.View)]
    [EndpointSummary("Get one Comment Types record.")]
    [ProducesResponseType<CommentTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string commentTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([commentTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.CommentType, PermissionLevel.Update)]
    [EndpointSummary("Create a Comment Types record.")]
    [ProducesResponseType<CommentTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateCommentTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { commentTypeCd = result.Value.CommentTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{commentTypeCd}")]
    [HasPermission(LegacyMenus.CommentType, PermissionLevel.Update)]
    [EndpointSummary("Update a Comment Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<CommentTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string commentTypeCd, UpdateCommentTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([commentTypeCd], request, ct));

    [HttpDelete("{commentTypeCd}")]
    [HasPermission(LegacyMenus.CommentType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Comment Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string commentTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([commentTypeCd], ParseRowVersion(ifMatch), ct));
}
