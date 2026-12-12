using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Utilities;

/// <summary>Mass Update Labor Comments (legacy menu "UpdateLaborComments").</summary>
internal sealed class LaborCommentEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.UtilityLaborComments;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/utilities/labor-comments")
            .WithTags("Utilities")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("statuses", GetStatusesAsync)
            .WithName("GetLaborCommentStatuses")
            .WithSummary("Active labor statuses except Closed and Cancelled.")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("comment-types", GetCommentTypes)
            .WithName("GetLaborCommentTypes")
            .WithSummary("The legacy comment types: Problem (LAB-PROB) and Dispatch (LAB-DIS).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("service-types", GetServiceTypesAsync)
            .WithName("GetLaborCommentServiceTypes")
            .WithSummary("Active labor service types billed on the client contract. ?clientId=&contractCode=")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("tickets", GetTicketsAsync)
            .WithName("GetLaborCommentTickets")
            .WithSummary("Open labor tickets of the client contract with their comment of the comment type. ?clientId=&contractCode=&serviceTypeCode=&statusCode=&commentTypeCode=")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapPost("update", UpdateAsync)
            .WithName("UpdateLaborComments")
            .WithSummary("Replace the comment of the comment type on the selected tickets (usp_UpdateOrderLaborComment); returns the tickets changed by someone else.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem();
    }

    private static async Task<Ok<IReadOnlyList<UtilityCodeOption>>> GetStatusesAsync(ILaborCommentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetStatusesAsync(ct));

    private static Ok<IReadOnlyList<UtilityCodeOption>> GetCommentTypes() => TypedResults.Ok(LaborCommentService.CommentTypes);

    private static async Task<Results<Ok<IReadOnlyList<UtilityCodeOption>>, ProblemHttpResult>> GetServiceTypesAsync(
        int? clientId, string? contractCode, ILaborCommentService service, CancellationToken ct) =>
        (await service.GetServiceTypesAsync(clientId, contractCode, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<LaborCommentTicketDto>>, ProblemHttpResult>> GetTicketsAsync(
        int? clientId, string? contractCode, string? serviceTypeCode, string? statusCode, string? commentTypeCode,
        ILaborCommentService service, CancellationToken ct) =>
        (await service.GetTicketsAsync(new LaborCommentSearch(clientId, contractCode, serviceTypeCode, statusCode, commentTypeCode), ct)).ToOk();

    private static async Task<Results<Ok<UpdateLaborCommentsResult>, ProblemHttpResult>> UpdateAsync(
        UpdateLaborCommentsRequest request, ILaborCommentService service, CancellationToken ct) =>
        (await service.UpdateAsync(request, ct)).ToOk();
}
