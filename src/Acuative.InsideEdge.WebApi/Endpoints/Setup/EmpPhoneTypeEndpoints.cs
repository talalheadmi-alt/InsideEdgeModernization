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

internal sealed class EmpPhoneTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetEmpPhoneType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/employee-phone-types")
            .WithTags("Employee Phone Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetEmpPhoneTypeList")
            .WithSummary("List Employee Phone Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.EmpPhoneType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{empPhoneTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Employee Phone Types record.")
            .RequirePermission(LegacyMenus.EmpPhoneType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateEmpPhoneType")
            .WithSummary("Create a Employee Phone Types record.")
            .RequirePermission(LegacyMenus.EmpPhoneType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{empPhoneTypeCd}", UpdateAsync)
            .WithName("UpdateEmpPhoneType")
            .WithSummary("Update a Employee Phone Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.EmpPhoneType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{empPhoneTypeCd}", DeleteAsync)
            .WithName("DeleteEmpPhoneType")
            .WithSummary("Deactivate a Employee Phone Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.EmpPhoneType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<EmpPhoneTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IEmpPhoneTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<EmpPhoneTypeDto>, ProblemHttpResult>> GetAsync(
        string empPhoneTypeCd, IEmpPhoneTypeService service, CancellationToken ct) =>
        (await service.GetAsync([empPhoneTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<EmpPhoneTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateEmpPhoneTypeRequest request, IEmpPhoneTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { empPhoneTypeCd = dto.EmpPhoneTypeCd });

    private static async Task<Results<Ok<EmpPhoneTypeDto>, ProblemHttpResult>> UpdateAsync(
        string empPhoneTypeCd, UpdateEmpPhoneTypeRequest request, IEmpPhoneTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([empPhoneTypeCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string empPhoneTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, IEmpPhoneTypeService service, CancellationToken ct) =>
        (await service.DeleteAsync([empPhoneTypeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
