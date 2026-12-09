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

internal sealed class EmailEndpoints : IEndpointGroup
{
    private const string GetName = "GetEmail";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/email-formats")
            .WithTags("Application Email Format")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetEmailList")
            .WithSummary("List Application Email Format (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Email, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{emailId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Application Email Format record.")
            .RequirePermission(LegacyMenus.Email, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateEmail")
            .WithSummary("Create a Application Email Format record.")
            .RequirePermission(LegacyMenus.Email, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{emailId:int}", UpdateAsync)
            .WithName("UpdateEmail")
            .WithSummary("Update a Application Email Format record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Email, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{emailId:int}", DeleteAsync)
            .WithName("DeleteEmail")
            .WithSummary("Deactivate a Application Email Format record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.Email, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<EmailDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IEmailService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<EmailDto>, ProblemHttpResult>> GetAsync(
        short emailId, IEmailService service, CancellationToken ct) =>
        (await service.GetAsync([emailId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<EmailDto>, ProblemHttpResult>> CreateAsync(
        CreateEmailRequest request, IEmailService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { emailId = dto.EmailId });

    private static async Task<Results<Ok<EmailDto>, ProblemHttpResult>> UpdateAsync(
        short emailId, UpdateEmailRequest request, IEmailService service, CancellationToken ct) =>
        (await service.UpdateAsync([emailId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        short emailId, [FromHeader(Name = "If-Match")] string? ifMatch, IEmailService service, CancellationToken ct) =>
        (await service.DeleteAsync([emailId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
