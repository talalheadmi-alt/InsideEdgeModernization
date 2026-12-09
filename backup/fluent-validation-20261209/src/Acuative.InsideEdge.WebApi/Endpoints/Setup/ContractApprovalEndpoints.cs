using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Application.Setup.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup;

internal sealed class ContractApprovalEndpoints : IEndpointGroup
{
    private const string GetName = "GetContractApproval";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/contract-approvals")
            .WithTags("Contract Approval Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetContractApprovalList")
            .WithSummary("List Contract Approval Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ContractApproval, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{contractApprovalCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Contract Approval Codes record.")
            .RequirePermission(LegacyMenus.ContractApproval, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateContractApproval")
            .WithSummary("Create a Contract Approval Codes record.")
            .RequirePermission(LegacyMenus.ContractApproval, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{contractApprovalCd}", UpdateAsync)
            .WithName("UpdateContractApproval")
            .WithSummary("Update a Contract Approval Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ContractApproval, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{contractApprovalCd}", DeleteAsync)
            .WithName("DeleteContractApproval")
            .WithSummary("Deactivate a Contract Approval Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.ContractApproval, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ContractApprovalDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IContractApprovalService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ContractApprovalDto>, ProblemHttpResult>> GetAsync(
        string contractApprovalCd, IContractApprovalService service, CancellationToken ct) =>
        (await service.GetAsync([contractApprovalCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ContractApprovalDto>, ProblemHttpResult>> CreateAsync(
        CreateContractApprovalRequest request, IContractApprovalService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { contractApprovalCd = dto.ContractApprovalCd });

    private static async Task<Results<Ok<ContractApprovalDto>, ProblemHttpResult>> UpdateAsync(
        string contractApprovalCd, UpdateContractApprovalRequest request, IContractApprovalService service, CancellationToken ct) =>
        (await service.UpdateAsync([contractApprovalCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string contractApprovalCd, [FromHeader(Name = "If-Match")] string? ifMatch, IContractApprovalService service, CancellationToken ct) =>
        (await service.DeleteAsync([contractApprovalCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
