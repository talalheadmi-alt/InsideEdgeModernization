using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Domain.Setup.Labor;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Labor.Services;

/// <summary>The Labor Codes screen (legacy menu "Labor Codes"): labor codes, their search and the dropdowns of the form.</summary>
public interface ILaborCodeService : IGenericService<LaborCode, LaborCodeDto, CreateLaborCodeRequest, UpdateLaborCodeRequest>
{
    /// <summary>Legacy search modes "Labor CD", "Labor Desc" and "Labor Class Code", paged on the server.</summary>
    Task<Result<PagedResult<LaborCodeListItem>>> SearchAsync(LaborCodeSearch search, CancellationToken ct = default);

    Task<IReadOnlyList<LaborCodeOption>> GetLaborTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<LaborCodeOption>> GetLaborClassesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<LaborTaxCodeOption>> GetTaxCodesAsync(CancellationToken ct = default);

    /// <summary>The signed-in user's sub-form permission "labor rates" (Client Profile).</summary>
    Task<LaborCodeScreenOptions> GetOptionsAsync(CancellationToken ct = default);
}

/// <summary>
/// The labor rates of a client contract (legacy Client Profile\LaborRates.cs over dbo.cc_labor_rates). Every call needs
/// the legacy sub-form permission "labor rates" of "Client Profile": View to read, Update to write.
/// </summary>
public interface ILaborRateService
{
    Task<Result<IReadOnlyList<LaborRateClientOption>>> SearchClientsAsync(string? search, CancellationToken ct = default);

    Task<Result<IReadOnlyList<LaborRateContractOption>>> GetContractsAsync(int clientId, CancellationToken ct = default);

    Task<Result<LaborRateSheetDto>> GetSheetAsync(int clientId, string? contractCd, CancellationToken ct = default);

    Task<Result<LaborRateSaveResult>> SaveAsync(SaveLaborRatesRequest request, CancellationToken ct = default);

    Task<Result<LaborRateCopyResult>> CopyAsync(CopyLaborRatesRequest request, CancellationToken ct = default);
}
