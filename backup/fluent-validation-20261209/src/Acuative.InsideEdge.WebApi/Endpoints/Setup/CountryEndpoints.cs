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

internal sealed class CountryEndpoints : IEndpointGroup
{
    private const string GetName = "GetCountry";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/countries")
            .WithTags("Country Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCountryList")
            .WithSummary("List Country Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Country, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{countryCode}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Country Codes record.")
            .RequirePermission(LegacyMenus.Country, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCountry")
            .WithSummary("Create a Country Codes record.")
            .RequirePermission(LegacyMenus.Country, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{countryCode}", UpdateAsync)
            .WithName("UpdateCountry")
            .WithSummary("Update a Country Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Country, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{countryCode}", DeleteAsync)
            .WithName("DeleteCountry")
            .WithSummary("Deactivate a Country Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.Country, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CountryDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICountryService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CountryDto>, ProblemHttpResult>> GetAsync(
        string countryCode, ICountryService service, CancellationToken ct) =>
        (await service.GetAsync([countryCode], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CountryDto>, ProblemHttpResult>> CreateAsync(
        CreateCountryRequest request, ICountryService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { countryCode = dto.CountryCode });

    private static async Task<Results<Ok<CountryDto>, ProblemHttpResult>> UpdateAsync(
        string countryCode, UpdateCountryRequest request, ICountryService service, CancellationToken ct) =>
        (await service.UpdateAsync([countryCode], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string countryCode, [FromHeader(Name = "If-Match")] string? ifMatch, ICountryService service, CancellationToken ct) =>
        (await service.DeleteAsync([countryCode], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
