using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Application.Setup.Labor.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Labor;

/// <summary>
/// Labor codes (legacy menu "Labor Codes") and the labor rates of client contracts. Hand-written; no DELETE (a code is
/// deactivated with activeInd = N). Labor codes can contain '/', so one code is addressed with ?laborCd= instead of a
/// route segment. The labor rates also need the legacy sub-form permission "labor rates" of "Client Profile" (View to
/// read, Update to write), which the labor rate service checks.
/// </summary>
internal sealed class LaborCodeEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.LaborCode;
    private const string GetName = "GetLaborCode";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/labor-codes")
            .WithTags("Labor Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", SearchAsync)
            .WithName("GetLaborCodeList")
            .WithSummary("List labor codes (paged): ?searchBy=code|description|class, search (first letters of the code or description), laborClassCd, activeOnly, sortBy, desc.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("by-code", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one labor code (?laborCd=).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateLaborCode")
            .WithSummary("Create a labor code (Active is checked when not sent; blank List Price, ETC and Number of Trips are 0).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("by-code", UpdateAsync)
            .WithName("UpdateLaborCode")
            .WithSummary("Update a labor code (?laborCd=). Send the rowVersion you read; the code cannot change.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("options", GetOptionsAsync)
            .WithName("GetLaborCodeOptions")
            .WithSummary("The user's sub-form permission laborRatesPermission (Client Profile, labor rates).")
            .RequirePermission(Menu, PermissionLevel.View);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("labor-types", GetLaborTypesAsync)
            .WithName("GetLaborCodeTypeOptions")
            .WithSummary("Active labor types.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("labor-classes", GetLaborClassesAsync)
            .WithName("GetLaborCodeClassOptions")
            .WithSummary("Active labor classes.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("tax-codes", GetTaxCodesAsync)
            .WithName("GetLaborCodeTaxCodeOptions")
            .WithSummary("Active tax codes: the tax code type (saved), its accounting code and description.")
            .RequirePermission(Menu, PermissionLevel.View);

        var rates = group.MapGroup("rates");
        rates.MapGet("", GetRatesAsync)
            .WithName("GetLaborRates")
            .WithSummary("The labor rates of one client contract (?clientId=&contractCd=): at most 192 cells, 24 hours by 8 days.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        rates.MapPut("", SaveRatesAsync)
            .WithName("SaveLaborRates")
            .WithSummary("Save changed labor rates of a contract in one transaction. Cells that exist send the rowVersion they read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        rates.MapPost("copy", CopyRatesAsync)
            .WithName("CopyLaborRates")
            .WithSummary("Replace the labor rates of a contract with those of another contract, or with the standard rates (useStandardRates).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        rates.MapGet("lookups/clients", SearchRateClientsAsync)
            .WithName("GetLaborRateClientOptions")
            .WithSummary("Clients with contracts, by id or first letters of the name (?search=); at most 50 rows.")
            .RequirePermission(Menu, PermissionLevel.View);
        rates.MapGet("lookups/contracts", GetRateContractsAsync)
            .WithName("GetLaborRateContractOptions")
            .WithSummary("The contracts of a client (?clientId=) with their number of labor rates.")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<LaborCodeListItem>>, ProblemHttpResult>> SearchAsync(
        string? searchBy, string? search, string? laborClassCd, bool? activeOnly, int? page, int? pageSize, string? sortBy, bool? desc,
        ILaborCodeService service, CancellationToken ct) =>
        (await service.SearchAsync(
            new LaborCodeSearch
            {
                SearchBy = searchBy ?? LaborCodeText.SearchByCode,
                Text = search,
                LaborClassCd = laborClassCd,
                ActiveOnly = activeOnly ?? false,
                Page = page ?? 1,
                PageSize = pageSize ?? PageRequest.DefaultPageSize,
                SortBy = sortBy,
                Descending = desc ?? false,
            },
            ct)).ToOk();

    private static async Task<Results<Ok<LaborCodeDto>, ProblemHttpResult>> GetAsync(string laborCd, ILaborCodeService service, CancellationToken ct) =>
        (await service.GetAsync([laborCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<LaborCodeDto>, ProblemHttpResult>> CreateAsync(
        CreateLaborCodeRequest request, ILaborCodeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { laborCd = dto.LaborCd });

    private static async Task<Results<Ok<LaborCodeDto>, ProblemHttpResult>> UpdateAsync(
        string laborCd, UpdateLaborCodeRequest request, ILaborCodeService service, CancellationToken ct) =>
        (await service.UpdateAsync([laborCd], request, ct)).ToOk();

    private static async Task<Ok<LaborCodeScreenOptions>> GetOptionsAsync(ILaborCodeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Ok<IReadOnlyList<LaborCodeOption>>> GetLaborTypesAsync(ILaborCodeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetLaborTypesAsync(ct));

    private static async Task<Ok<IReadOnlyList<LaborCodeOption>>> GetLaborClassesAsync(ILaborCodeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetLaborClassesAsync(ct));

    private static async Task<Ok<IReadOnlyList<LaborTaxCodeOption>>> GetTaxCodesAsync(ILaborCodeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetTaxCodesAsync(ct));

    private static async Task<Results<Ok<LaborRateSheetDto>, ProblemHttpResult>> GetRatesAsync(
        int clientId, string? contractCd, ILaborRateService service, CancellationToken ct) =>
        (await service.GetSheetAsync(clientId, contractCd, ct)).ToOk();

    private static async Task<Results<Ok<LaborRateSaveResult>, ProblemHttpResult>> SaveRatesAsync(
        SaveLaborRatesRequest request, ILaborRateService service, CancellationToken ct) =>
        (await service.SaveAsync(request, ct)).ToOk();

    private static async Task<Results<Ok<LaborRateCopyResult>, ProblemHttpResult>> CopyRatesAsync(
        CopyLaborRatesRequest request, ILaborRateService service, CancellationToken ct) =>
        (await service.CopyAsync(request, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<LaborRateClientOption>>, ProblemHttpResult>> SearchRateClientsAsync(
        string? search, ILaborRateService service, CancellationToken ct) =>
        (await service.SearchClientsAsync(search, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<LaborRateContractOption>>, ProblemHttpResult>> GetRateContractsAsync(
        int clientId, ILaborRateService service, CancellationToken ct) =>
        (await service.GetContractsAsync(clientId, ct)).ToOk();
}
