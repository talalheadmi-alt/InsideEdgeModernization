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

[Route("api/holidays")]
[Tags("Holidays")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class HolidaysController(IGenericService<Holiday, HolidayDto, CreateHolidayRequest, UpdateHolidayRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.Holiday, PermissionLevel.View)]
    [EndpointSummary("List Holidays (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<HolidayDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{holidayDt:datetime}")]
    [HasPermission(LegacyMenus.Holiday, PermissionLevel.View)]
    [EndpointSummary("Get one Holidays record.")]
    [ProducesResponseType<HolidayDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(DateTime holidayDt, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([holidayDt], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.Holiday, PermissionLevel.Update)]
    [EndpointSummary("Create a Holidays record.")]
    [ProducesResponseType<HolidayDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateHolidayRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { holidayDt = RouteDate(result.Value.HolidayDt) }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{holidayDt:datetime}")]
    [HasPermission(LegacyMenus.Holiday, PermissionLevel.Update)]
    [EndpointSummary("Update a Holidays record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<HolidayDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(DateTime holidayDt, UpdateHolidayRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([holidayDt], request, ct));
}
