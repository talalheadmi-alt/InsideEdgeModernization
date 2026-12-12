namespace Acuative.InsideEdge.Application.Setup.Labor.Contracts;

/// <summary>Limits and fixed values of the labor rates (dbo.cc_labor_rates, legacy Client Profile\LaborRates.cs).</summary>
public static class LaborRateText
{
    /// <summary>Day columns: 1 Sunday to 7 Saturday, 8 Holiday.</summary>
    public const int Days = 8;

    /// <summary>Hour rows: 1 (12-1AM) to 24 (11-12AM).</summary>
    public const int Hours = 24;

    /// <summary>One contract has at most one rate per day and hour.</summary>
    public const int MaxRates = Days * Hours;

    public const int ContractCdMaxLength = 18;

    /// <summary>The standard labor rates (legacy "DEFAULT" contract of client -1), the copy source when a contract is not found.</summary>
    public const int StandardClientId = -1;

    public const string StandardContractCd = "DEFAULT";

    public const int ClientSearchLimit = 50;

    public const int ClientSearchMaxLength = 40;
}

/// <summary>One cell of the labor rate grid (cc_labor_rates row).</summary>
public sealed class LaborRateDto
{
    public int DayId { get; set; }

    public int HourId { get; set; }

    /// <summary>"Rate/Min" of the legacy grid.</summary>
    public decimal StraightTimeRate { get; set; }

    /// <summary>"Hrs" of the legacy grid.</summary>
    public decimal MinimumBillingHours { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>The labor rates of one client contract (at most 192 cells: 24 hours by 8 days).</summary>
public sealed class LaborRateSheetDto
{
    public int ClientId { get; set; }

    public string? ClientName { get; set; }

    public string ContractCd { get; set; } = string.Empty;

    public string? ContractName { get; set; }

    /// <summary>A finalized contract shows its rates read-only (legacy ClientContract.btnLbrRates_Click).</summary>
    public bool IsFinalized { get; set; }

    public IReadOnlyList<LaborRateDto> Rates { get; set; } = [];
}

/// <summary>The client contract facts the labor rates need (legacy CheckClientContract: v_client joined to v_client_contract).</summary>
public sealed record LaborRateContractFacts(int ClientId, string? ClientName, string ContractCd, string? ContractName, bool IsFinalized);

/// <summary>A client that has at least one contract (client search of the labor rates).</summary>
public sealed record LaborRateClientOption(int ClientId, string ClientName, string ActiveInd);

/// <summary>A contract of a client, with the number of labor rates it has.</summary>
public sealed record LaborRateContractOption(string ContractCd, string? ContractName, string FinalizedInd, DateTime EndDt, int RateCount);

/// <summary>A changed cell. Cells that exist send the rowVersion they read; a cell without a row is inserted.</summary>
public sealed class LaborRateCellRequest
{
    public int? DayId { get; set; }

    public int? HourId { get; set; }

    public decimal? StraightTimeRate { get; set; }

    public decimal? MinimumBillingHours { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>
/// Legacy "Save Changes": the cells of every changed hour (the legacy grid sends all eight days of a changed hour row
/// with the timestamps it read). One transaction; a cell changed by another user rolls everything back.
/// </summary>
public sealed class SaveLaborRatesRequest
{
    public int? ClientId { get; set; }

    public string? ContractCd { get; set; }

    public IReadOnlyList<LaborRateCellRequest>? Rates { get; set; }
}

/// <summary>
/// Legacy "Copy another Contract's Labor Rates": replaces the rates of the contract with the rates of another contract,
/// or with the standard rates (UseStandardRates, the legacy answer Yes to message 117).
/// </summary>
public sealed class CopyLaborRatesRequest
{
    public int? ClientId { get; set; }

    public string? ContractCd { get; set; }

    public int? FromClientId { get; set; }

    public string? FromContractCd { get; set; }

    public bool UseStandardRates { get; set; }
}

/// <summary>Validated cell of a save (the store writes it as it is).</summary>
public sealed record LaborRateCellValues(byte DayId, byte HourId, decimal StraightTimeRate, decimal MinimumBillingHours, byte[]? RowVersion);

/// <summary>Legacy message 136: the number of hour rows processed, and the rates as saved.</summary>
public sealed record LaborRateSaveResult(int ProcessedHours, LaborRateSheetDto Sheet);

/// <summary>Legacy message 139: the number of rates copied, and the rates of the contract after the copy.</summary>
public sealed record LaborRateCopyResult(int CopiedRates, LaborRateSheetDto Sheet);
