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

internal sealed class CountryShippingReqEndpoints : IEndpointGroup
{
    private const string GetName = "GetCountryShippingReq";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/country-shipping-requirements")
            .WithTags("Country Shipping Requirements")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCountryShippingReqList")
            .WithSummary("List Country Shipping Requirements (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.CountryShippingReq, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{shippingReqId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Country Shipping Requirements record.")
            .RequirePermission(LegacyMenus.CountryShippingReq, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCountryShippingReq")
            .WithSummary("Create a Country Shipping Requirements record.")
            .RequirePermission(LegacyMenus.CountryShippingReq, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{shippingReqId:int}", UpdateAsync)
            .WithName("UpdateCountryShippingReq")
            .WithSummary("Update a Country Shipping Requirements record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.CountryShippingReq, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{shippingReqId:int}", DeleteAsync)
            .WithName("DeleteCountryShippingReq")
            .WithSummary("Deactivate a Country Shipping Requirements record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.CountryShippingReq, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CountryShippingReqDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICountryShippingReqService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CountryShippingReqDto>, ProblemHttpResult>> GetAsync(
        int shippingReqId, ICountryShippingReqService service, CancellationToken ct) =>
        (await service.GetAsync([shippingReqId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CountryShippingReqDto>, ProblemHttpResult>> CreateAsync(
        CreateCountryShippingReqRequest request, ICountryShippingReqService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { shippingReqId = dto.ShippingReqId });

    private static async Task<Results<Ok<CountryShippingReqDto>, ProblemHttpResult>> UpdateAsync(
        int shippingReqId, UpdateCountryShippingReqRequest request, ICountryShippingReqService service, CancellationToken ct) =>
        (await service.UpdateAsync([shippingReqId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int shippingReqId, [FromHeader(Name = "If-Match")] string? ifMatch, ICountryShippingReqService service, CancellationToken ct) =>
        (await service.DeleteAsync([shippingReqId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
