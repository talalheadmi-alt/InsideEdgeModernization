namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class LineTypeDto
{
    public string LineTypeCd { get; set; } = string.Empty;
    public string LineTypeDesc { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
