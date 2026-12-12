using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Labor;

/// <summary>
/// dbo.labor (legacy Labor\LaborCodesandRates.cs, LaborComponent and usp_labor_Insert). Deactivated with active_ind,
/// never deleted. taxable_amt is not on the legacy screen and is not mapped: an insert leaves its default (0) and an
/// update never touches it, like usp_labor_Insert.
/// </summary>
public sealed class LaborCode : SetupEntity, IHasActiveFlag
{
    public string LaborCd { get; set; } = string.Empty;

    public string LaborTypeCd { get; set; } = string.Empty;

    public string LaborDesc { get; set; } = string.Empty;

    public decimal? ListPrice { get; set; }

    public string ActiveInd { get; set; } = ActiveFlag.Yes;

    public short? NumOfTrips { get; set; }

    public decimal? Etc { get; set; }

    public string? Comments { get; set; }

    public string? CommonInd { get; set; }

    public string? LaborClassCd { get; set; }

    public string? RestrictedInd { get; set; }

    public string? TaxCdType { get; set; }
}
