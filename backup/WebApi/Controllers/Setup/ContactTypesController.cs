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

[Route("api/contact-types")]
[Tags("Contact Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ContactTypesController(IGenericService<ContactType, ContactTypeDto, CreateContactTypeRequest, UpdateContactTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ContactType, PermissionLevel.View)]
    [EndpointSummary("List Contact Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ContactTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{contactTypeCd}")]
    [HasPermission(LegacyMenus.ContactType, PermissionLevel.View)]
    [EndpointSummary("Get one Contact Types record.")]
    [ProducesResponseType<ContactTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string contactTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([contactTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ContactType, PermissionLevel.Update)]
    [EndpointSummary("Create a Contact Types record.")]
    [ProducesResponseType<ContactTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateContactTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { contactTypeCd = result.Value.ContactTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{contactTypeCd}")]
    [HasPermission(LegacyMenus.ContactType, PermissionLevel.Update)]
    [EndpointSummary("Update a Contact Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ContactTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string contactTypeCd, UpdateContactTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([contactTypeCd], request, ct));

    [HttpDelete("{contactTypeCd}")]
    [HasPermission(LegacyMenus.ContactType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Contact Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string contactTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([contactTypeCd], ParseRowVersion(ifMatch), ct));
}
