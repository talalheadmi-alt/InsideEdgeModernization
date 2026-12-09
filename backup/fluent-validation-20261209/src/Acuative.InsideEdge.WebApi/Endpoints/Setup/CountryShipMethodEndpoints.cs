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

internal sealed class CountryShipMethodEndpoints : IEndpointGroup
{
    private const string GetName = "GetCountryShipMethod";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/country-shipping-methods")
            .WithTags("Country Shipping Methods")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCountryShipMethodList")
            .WithSummary("List Country Shipping Methods (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.CountryShipMethod, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{shipMethodId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Country Shipping Methods record.")
            .RequirePermission(LegacyMenus.CountryShipMethod, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCountryShipMethod")
            .WithSummary("Create a Country Shipping Methods record.")
            .RequirePermission(LegacyMenus.CountryShipMethod, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{shipMethodId:int}", UpdateAsync)
            .WithName("UpdateCountryShipMethod")
            .WithSummary("Update a Country Shipping Methods record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.CountryShipMethod, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{shipMethodId:int}", DeleteAsync)
            .WithName("DeleteCountryShipMethod")
            .WithSummary("Deactivate a Country Shipping Methods record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.CountryShipMethod, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CountryShipMethodDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICountryShipMethodService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CountryShipMethodDto>, ProblemHttpResult>> GetAsync(
        int shipMethodId, ICountryShipMethodService service, CancellationToken ct) =>
        (await service.GetAsync([shipMethodId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CountryShipMethodDto>, ProblemHttpResult>> CreateAsync(
        CreateCountryShipMethodRequest request, ICountryShipMethodService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { shipMethodId = dto.ShipMethodId });

    private static async Task<Results<Ok<CountryShipMethodDto>, ProblemHttpResult>> UpdateAsync(
        int shipMethodId, UpdateCountryShipMethodRequest request, ICountryShipMethodService service, CancellationToken ct) =>
        (await service.UpdateAsync([shipMethodId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int shipMethodId, [FromHeader(Name = "If-Match")] string? ifMatch, ICountryShipMethodService service, CancellationToken ct) =>
        (await service.DeleteAsync([shipMethodId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
