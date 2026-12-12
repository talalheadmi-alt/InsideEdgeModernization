namespace Acuative.InsideEdge.Application.Setup.Labor.Contracts;

public sealed class LaborTypeDto
{
    public string LaborTypeCd { get; set; } = string.Empty;
    public string LaborTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
