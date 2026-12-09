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

internal sealed class ServiceTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetServiceType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/service-types")
            .WithTags("Service Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetServiceTypeList")
            .WithSummary("List Service Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ServiceType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{serviceTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Service Types record.")
            .RequirePermission(LegacyMenus.ServiceType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateServiceType")
            .WithSummary("Create a Service Types record.")
            .RequirePermission(LegacyMenus.ServiceType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{serviceTypeCd}", UpdateAsync)
            .WithName("UpdateServiceType")
            .WithSummary("Update a Service Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ServiceType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{serviceTypeCd}", DeleteAsync)
            .WithName("DeleteServiceType")
            .WithSummary("Deactivate a Service Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.ServiceType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ServiceTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IServiceTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ServiceTypeDto>, ProblemHttpResult>> GetAsync(
        string serviceTypeCd, IServiceTypeService service, CancellationToken ct) =>
        (await service.GetAsync([serviceTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ServiceTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateServiceTypeRequest request, IServiceTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { serviceTypeCd = dto.ServiceTypeCd });

    private static async Task<Results<Ok<ServiceTypeDto>, ProblemHttpResult>> UpdateAsync(
        string serviceTypeCd, UpdateServiceTypeRequest request, IServiceTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([serviceTypeCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string serviceTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, IServiceTypeService service, CancellationToken ct) =>
        (await service.DeleteAsync([serviceTypeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
