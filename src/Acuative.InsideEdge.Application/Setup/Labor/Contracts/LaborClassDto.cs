namespace Acuative.InsideEdge.Application.Setup.Labor.Contracts;

public sealed class LaborClassDto
{
    public string LaborClassCd { get; set; } = string.Empty;
    public string LaborClassDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
