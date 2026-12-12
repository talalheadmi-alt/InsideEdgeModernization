using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Products;

/// <summary>dbo.manufacturer (legacy Manufacturer screen and usp_i_u_manufacturer). Deactivated with active_ind, never deleted.</summary>
public sealed class Manufacturer : SetupEntity, IHasActiveFlag
{
    public int ManufId { get; set; }

    public string ManufName { get; set; } = string.Empty;

    public string ManufShortName { get; set; } = string.Empty;

    public string? ManufAddr1 { get; set; }

    public string? ManufAddr2 { get; set; }

    public string? ManufCity { get; set; }

    public string? ManufState { get; set; }

    public string? ManufZip { get; set; }

    public string ManufPhoneNum { get; set; } = string.Empty;

    public string? ManufPhoneExt { get; set; }

    public string ManufCountry { get; set; } = string.Empty;

    public string? GlManufCd { get; set; }

    public string ActiveInd { get; set; } = ActiveFlag.Yes;

    /// <summary>Not on the legacy screen (the save procedure never sets it); new rows get the column default 'Y'.</summary>
    public string AllowCodeoffInd { get; set; } = ActiveFlag.Yes;
}
