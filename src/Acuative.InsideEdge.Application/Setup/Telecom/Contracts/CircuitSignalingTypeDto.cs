namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class CircuitSignalingTypeDto
{
    public string SignalingTypeCd { get; set; } = string.Empty;
    public string SignalingTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
