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

[Route("api/contract-coverages")]
[Tags("Contract Coverage Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ContractCoveragesController(IGenericService<ContractCoverage, ContractCoverageDto, CreateContractCoverageRequest, UpdateContractCoverageRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ContractCoverage, PermissionLevel.View)]
    [EndpointSummary("List Contract Coverage Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ContractCoverageDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{contractCoverCd}")]
    [HasPermission(LegacyMenus.ContractCoverage, PermissionLevel.View)]
    [EndpointSummary("Get one Contract Coverage Codes record.")]
    [ProducesResponseType<ContractCoverageDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string contractCoverCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([contractCoverCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ContractCoverage, PermissionLevel.Update)]
    [EndpointSummary("Create a Contract Coverage Codes record.")]
    [ProducesResponseType<ContractCoverageDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateContractCoverageRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { contractCoverCd = result.Value.ContractCoverCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{contractCoverCd}")]
    [HasPermission(LegacyMenus.ContractCoverage, PermissionLevel.Update)]
    [EndpointSummary("Update a Contract Coverage Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ContractCoverageDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string contractCoverCd, UpdateContractCoverageRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([contractCoverCd], request, ct));

    [HttpDelete("{contractCoverCd}")]
    [HasPermission(LegacyMenus.ContractCoverage, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Contract Coverage Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string contractCoverCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([contractCoverCd], ParseRowVersion(ifMatch), ct));
}
