namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class LineNumOptionDto
{
    public string LineNumOptionCd { get; set; } = string.Empty;
    public string LineNumOptionDesc { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
