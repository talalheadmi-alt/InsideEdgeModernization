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

internal sealed class ContactTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetContactType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/contact-types")
            .WithTags("Contact Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetContactTypeList")
            .WithSummary("List Contact Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ContactType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{contactTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Contact Types record.")
            .RequirePermission(LegacyMenus.ContactType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateContactType")
            .WithSummary("Create a Contact Types record.")
            .RequirePermission(LegacyMenus.ContactType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{contactTypeCd}", UpdateAsync)
            .WithName("UpdateContactType")
            .WithSummary("Update a Contact Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ContactType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{contactTypeCd}", DeleteAsync)
            .WithName("DeleteContactType")
            .WithSummary("Deactivate a Contact Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.ContactType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ContactTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IContactTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ContactTypeDto>, ProblemHttpResult>> GetAsync(
        string contactTypeCd, IContactTypeService service, CancellationToken ct) =>
        (await service.GetAsync([contactTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ContactTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateContactTypeRequest request, IContactTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { contactTypeCd = dto.ContactTypeCd });

    private static async Task<Results<Ok<ContactTypeDto>, ProblemHttpResult>> UpdateAsync(
        string contactTypeCd, UpdateContactTypeRequest request, IContactTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([contactTypeCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string contactTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, IContactTypeService service, CancellationToken ct) =>
        (await service.DeleteAsync([contactTypeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
