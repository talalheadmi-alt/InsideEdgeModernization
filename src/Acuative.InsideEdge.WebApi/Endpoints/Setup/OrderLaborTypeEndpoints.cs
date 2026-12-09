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

internal sealed class OrderLaborTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetOrderLaborType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/labor-ticket-types")
            .WithTags("Labor Ticket Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetOrderLaborTypeList")
            .WithSummary("List Labor Ticket Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.OrderLaborType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{orderLaborTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Labor Ticket Types record.")
            .RequirePermission(LegacyMenus.OrderLaborType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateOrderLaborType")
            .WithSummary("Create a Labor Ticket Types record.")
            .RequirePermission(LegacyMenus.OrderLaborType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{orderLaborTypeCd}", UpdateAsync)
            .WithName("UpdateOrderLaborType")
            .WithSummary("Update a Labor Ticket Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.OrderLaborType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{orderLaborTypeCd}", DeleteAsync)
            .WithName("DeleteOrderLaborType")
            .WithSummary("Deactivate a Labor Ticket Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.OrderLaborType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<OrderLaborTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IOrderLaborTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<OrderLaborTypeDto>, ProblemHttpResult>> GetAsync(
        string orderLaborTypeCd, IOrderLaborTypeService service, CancellationToken ct) =>
        (await service.GetAsync([orderLaborTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<OrderLaborTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateOrderLaborTypeRequest request, IOrderLaborTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { orderLaborTypeCd = dto.OrderLaborTypeCd });

    private static async Task<Results<Ok<OrderLaborTypeDto>, ProblemHttpResult>> UpdateAsync(
        string orderLaborTypeCd, UpdateOrderLaborTypeRequest request, IOrderLaborTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([orderLaborTypeCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string orderLaborTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, IOrderLaborTypeService service, CancellationToken ct) =>
        (await service.DeleteAsync([orderLaborTypeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
