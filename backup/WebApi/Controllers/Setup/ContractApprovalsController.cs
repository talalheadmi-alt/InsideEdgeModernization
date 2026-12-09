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

[Route("api/contract-approvals")]
[Tags("Contract Approval Codes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
public sealed class ContractApprovalsController(IGenericService<ContractApproval, ContractApprovalDto, CreateContractApprovalRequest, UpdateContractApprovalRequest> service) : ApiControllerBase
{
    [HttpGet]
    [HasPermission(LegacyMenus.ContractApproval, PermissionLevel.View)]
    [EndpointSummary("List Contract Approval Codes (paged; search, sort and filter by field).")]
    [ProducesResponseType<PagedResult<ContractApprovalDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> GetList([FromQuery] ListQuery query, CancellationToken ct) =>
        ToActionResult(await service.GetPageAsync(query.ToPageRequest(Request.Query), ct));

    [HttpGet("{contractApprovalCd}")]
    [HasPermission(LegacyMenus.ContractApproval, PermissionLevel.View)]
    [EndpointSummary("Get one Contract Approval Codes record.")]
    [ProducesResponseType<ContractApprovalDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(string contractApprovalCd, CancellationToken ct) =>
        ToActionResult(await service.GetAsync([contractApprovalCd], ct));

    [HttpPost]
    [HasPermission(LegacyMenus.ContractApproval, PermissionLevel.Update)]
    [EndpointSummary("Create a Contract Approval Codes record.")]
    [ProducesResponseType<ContractApprovalDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateContractApprovalRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { contractApprovalCd = result.Value.ContractApprovalCd }, result.Value)
            : ErrorResult(result.Error);
    }

    [HttpPut("{contractApprovalCd}")]
    [HasPermission(LegacyMenus.ContractApproval, PermissionLevel.Update)]
    [EndpointSummary("Update a Contract Approval Codes record. Send the rowVersion you read; keys cannot change.")]
    [ProducesResponseType<ContractApprovalDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Update(string contractApprovalCd, UpdateContractApprovalRequest request, CancellationToken ct) =>
        ToActionResult(await service.UpdateAsync([contractApprovalCd], request, ct));

    [HttpDelete("{contractApprovalCd}")]
    [HasPermission(LegacyMenus.ContractApproval, PermissionLevel.Update)]
    [EndpointSummary("Deactivate a Contract Approval Codes record (active flag set to N). Send its rowVersion in If-Match.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Delete(string contractApprovalCd, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct) =>
        ToNoContentResult(await service.DeleteAsync([contractApprovalCd], ParseRowVersion(ifMatch), ct));
}
