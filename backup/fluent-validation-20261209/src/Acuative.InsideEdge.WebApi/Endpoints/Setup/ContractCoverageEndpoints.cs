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

internal sealed class ContractCoverageEndpoints : IEndpointGroup
{
    private const string GetName = "GetContractCoverage";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/contract-coverages")
            .WithTags("Contract Coverage Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetContractCoverageList")
            .WithSummary("List Contract Coverage Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ContractCoverage, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{contractCoverCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Contract Coverage Codes record.")
            .RequirePermission(LegacyMenus.ContractCoverage, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateContractCoverage")
            .WithSummary("Create a Contract Coverage Codes record.")
            .RequirePermission(LegacyMenus.ContractCoverage, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{contractCoverCd}", UpdateAsync)
            .WithName("UpdateContractCoverage")
            .WithSummary("Update a Contract Coverage Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ContractCoverage, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{contractCoverCd}", DeleteAsync)
            .WithName("DeleteContractCoverage")
            .WithSummary("Deactivate a Contract Coverage Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.ContractCoverage, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ContractCoverageDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IContractCoverageService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ContractCoverageDto>, ProblemHttpResult>> GetAsync(
        string contractCoverCd, IContractCoverageService service, CancellationToken ct) =>
        (await service.GetAsync([contractCoverCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ContractCoverageDto>, ProblemHttpResult>> CreateAsync(
        CreateContractCoverageRequest request, IContractCoverageService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { contractCoverCd = dto.ContractCoverCd });

    private static async Task<Results<Ok<ContractCoverageDto>, ProblemHttpResult>> UpdateAsync(
        string contractCoverCd, UpdateContractCoverageRequest request, IContractCoverageService service, CancellationToken ct) =>
        (await service.UpdateAsync([contractCoverCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string contractCoverCd, [FromHeader(Name = "If-Match")] string? ifMatch, IContractCoverageService service, CancellationToken ct) =>
        (await service.DeleteAsync([contractCoverCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
