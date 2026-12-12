namespace Acuative.InsideEdge.Application.Setup.Geography.Contracts;

public sealed class StateDto
{
    public string StateCode { get; set; } = string.Empty;
    public string StateName { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public short? Zone { get; set; }
    public string? LatLongInd { get; set; }
    public decimal? LatLongLineNum { get; set; }
    public short? ZoneGtLatLongLineNum { get; set; }
    public short? ZoneLeLatLongLineNum { get; set; }
    public string TaxableServiceInd { get; set; } = string.Empty;
    public string TaxableProdInd { get; set; } = string.Empty;
    public string TaxableMaintInd { get; set; } = string.Empty;
    public string TaxableFreightInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
