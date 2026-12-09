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

internal sealed class PackageEndpoints : IEndpointGroup
{
    private const string GetName = "GetPackage";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/packages")
            .WithTags("Packages")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetPackageList")
            .WithSummary("List Packages (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Package, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{packageCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Packages record.")
            .RequirePermission(LegacyMenus.Package, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreatePackage")
            .WithSummary("Create a Packages record.")
            .RequirePermission(LegacyMenus.Package, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{packageCd}", UpdateAsync)
            .WithName("UpdatePackage")
            .WithSummary("Update a Packages record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Package, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{packageCd}", DeleteAsync)
            .WithName("DeletePackage")
            .WithSummary("Deactivate a Packages record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.Package, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<PackageDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IPackageService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<PackageDto>, ProblemHttpResult>> GetAsync(
        string packageCd, IPackageService service, CancellationToken ct) =>
        (await service.GetAsync([packageCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<PackageDto>, ProblemHttpResult>> CreateAsync(
        CreatePackageRequest request, IPackageService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { packageCd = dto.PackageCd });

    private static async Task<Results<Ok<PackageDto>, ProblemHttpResult>> UpdateAsync(
        string packageCd, UpdatePackageRequest request, IPackageService service, CancellationToken ct) =>
        (await service.UpdateAsync([packageCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string packageCd, [FromHeader(Name = "If-Match")] string? ifMatch, IPackageService service, CancellationToken ct) =>
        (await service.DeleteAsync([packageCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
