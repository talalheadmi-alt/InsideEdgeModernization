namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class CarrierPicCdDto
{
    public int CarrierId { get; set; }
    public string PicCd { get; set; } = string.Empty;
    public string? PicCdDesc { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
