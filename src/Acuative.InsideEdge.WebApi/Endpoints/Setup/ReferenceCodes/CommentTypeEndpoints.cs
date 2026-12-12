using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.ReferenceCodes;

internal sealed class CommentTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetCommentType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/comment-types")
            .WithTags("Comment Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCommentTypeList")
            .WithSummary("List Comment Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.CommentType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{commentTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Comment Types record.")
            .RequirePermission(LegacyMenus.CommentType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCommentType")
            .WithSummary("Create a Comment Types record.")
            .RequirePermission(LegacyMenus.CommentType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{commentTypeCd}", UpdateAsync)
            .WithName("UpdateCommentType")
            .WithSummary("Update a Comment Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.CommentType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CommentTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICommentTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CommentTypeDto>, ProblemHttpResult>> GetAsync(
        string commentTypeCd, ICommentTypeService service, CancellationToken ct) =>
        (await service.GetAsync([commentTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CommentTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateCommentTypeRequest request, ICommentTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { commentTypeCd = dto.CommentTypeCd });

    private static async Task<Results<Ok<CommentTypeDto>, ProblemHttpResult>> UpdateAsync(
        string commentTypeCd, UpdateCommentTypeRequest request, ICommentTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([commentTypeCd], request, ct)).ToOk();
}
