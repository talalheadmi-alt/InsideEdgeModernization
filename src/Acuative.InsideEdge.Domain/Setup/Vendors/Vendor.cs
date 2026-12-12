using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Vendors;

/// <summary>dbo.vendor (legacy Vendor screen and usp_vendor_i_u_vendor_details). Deactivated with active_ind, never deleted.</summary>
public sealed class Vendor : SetupEntity, IHasActiveFlag
{
    public int VndrId { get; set; }

    public string VndrName { get; set; } = string.Empty;

    public string? VndrAddr1 { get; set; }

    public string? VndrAddr2 { get; set; }

    public string? VndrCity { get; set; }

    public string? VndrState { get; set; }

    public string? VndrZip { get; set; }

    public string VndrCountry { get; set; } = string.Empty;

    public string VndrPhoneNum { get; set; } = string.Empty;

    /// <summary>Not on the legacy screen; kept as stored.</summary>
    public string? VndrPhoneExt { get; set; }

    public string ActiveInd { get; set; } = ActiveFlag.Yes;

    public string TermsCd { get; set; } = string.Empty;

    /// <summary>"Entered Date": the server date when the vendor was added; read-only on the screen.</summary>
    public DateTime EnteredDt { get; set; }

    public string? VndrEmail { get; set; }

    public string? VndrOrdEmail { get; set; }

    public string? AcctngVndrCd { get; set; }

    public string VndrTypeCd { get; set; } = string.Empty;

    public string? VndrCustId { get; set; }

    public string? VndrWebAddr { get; set; }

    public string? FedTaxId { get; set; }
}
