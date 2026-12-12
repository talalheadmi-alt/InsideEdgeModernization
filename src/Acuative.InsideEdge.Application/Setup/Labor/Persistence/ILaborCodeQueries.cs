using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.Application.Setup.Labor.Persistence;

/// <summary>Read-only queries of the Labor Codes screen (dbo.labor and the labor_type, labor_class and tax_code dropdowns).</summary>
public interface ILaborCodeQueries
{
    /// <summary>One page of labor codes for a validated search (legacy search control and LaborClassWindow).</summary>
    Task<PagedResult<LaborCodeListItem>> SearchAsync(LaborCodeSearch search, CancellationToken ct = default);

    /// <summary>Legacy GetLaborList(param): whether the code is already used.</summary>
    Task<bool> ExistsAsync(string laborCd, CancellationToken ct = default);

    /// <summary>Legacy strLaborType: v_labor_type where active_ind = 'Y'.</summary>
    Task<IReadOnlyList<LaborCodeOption>> GetActiveLaborTypesAsync(CancellationToken ct = default);

    /// <summary>Legacy strLaborClass: v_labor_class where active_ind = 'Y'.</summary>
    Task<IReadOnlyList<LaborCodeOption>> GetActiveLaborClassesAsync(CancellationToken ct = default);

    /// <summary>Legacy strLaborTaxType: tax_code joined to tax_code_type where tax_code.active_ind = 'Y'.</summary>
    Task<IReadOnlyList<LaborTaxCodeOption>> GetActiveTaxCodesAsync(CancellationToken ct = default);
}

/// <summary>Read-only queries of the labor rates (dbo.cc_labor_rates, client and client_contract). Always one contract at a time.</summary>
public interface ILaborRateQueries
{
    Task<LaborRateContractFacts?> FindContractAsync(int clientId, string contractCd, CancellationToken ct = default);

    /// <summary>The rates of one client contract (at most 192), ordered by hour and day.</summary>
    Task<IReadOnlyList<LaborRateDto>> GetRatesAsync(int clientId, string contractCd, CancellationToken ct = default);

    /// <summary>Clients with at least one contract, by id or by the first letters of the name (at most <paramref name="take"/>).</summary>
    Task<IReadOnlyList<LaborRateClientOption>> SearchClientsAsync(int? clientId, string? namePrefix, int take, CancellationToken ct = default);

    /// <summary>The contracts of a client with their number of labor rates.</summary>
    Task<IReadOnlyList<LaborRateContractOption>> GetContractsAsync(int clientId, CancellationToken ct = default);
}

/// <summary>Writes of the labor rates: the statements of the legacy usp_ClientContractLaborRates.</summary>
public interface ILaborRateStore
{
    /// <summary>
    /// Mode SCM, cell by cell: a cell that exists is updated when its curr_timestamp still matches (otherwise
    /// ConcurrencyConflictException), a missing cell is inserted. Sets last_update_userid and last_update_dt.
    /// </summary>
    Task SaveRatesAsync(int clientId, string contractCd, IReadOnlyList<LaborRateCellValues> cells, int userId, CancellationToken ct = default);

    /// <summary>
    /// Mode SFA: when the source contract has rates, deletes the rates of the contract and inserts a copy of the source
    /// rates. Returns the number of source rates (0: nothing was changed).
    /// </summary>
    Task<int> CopyRatesAsync(int clientId, string contractCd, int fromClientId, string fromContractCd, int userId, CancellationToken ct = default);
}
