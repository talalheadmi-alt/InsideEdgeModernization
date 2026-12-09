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

[Route("api/service-types")]
[Tags("Service Types")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ServiceTypesController(IGenericService<ServiceType, ServiceTypeDto, CreateServiceTypeRequest, UpdateServiceTypeRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ServiceType, PermissionLevel.View)]
    [EndpointSummary("List Service Types (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ServiceTypeDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{serviceTypeCd}")]
    [HasPermission(LegacyMenus.ServiceType, PermissionLevel.View)]
    [EndpointSummary("Get one Service Types record.")]
    [ProducesResponseType<ServiceTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string serviceTypeCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([serviceTypeCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ServiceType, PermissionLevel.Update)]
    [EndpointSummary("Create a Service Types record.")]
    [ProducesResponseType<ServiceTypeDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateServiceTypeRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { serviceTypeCd = result.Value.ServiceTypeCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{serviceTypeCd}")]
    [HasPermission(LegacyMenus.ServiceType, PermissionLevel.Update)]
    [EndpointSummary("Update a Service Types record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ServiceTypeDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string serviceTypeCd, UpdateServiceTypeRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([serviceTypeCd], request, ct));

    [HttpDelete("{serviceTypeCd}")]
    [HasPermission(LegacyMenus.ServiceType, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Service Types record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string serviceTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([serviceTypeCd], ParseRowVersion(ifMatch), ct));
}
