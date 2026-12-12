namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class CircuitInterfaceTypeDto
{
    public string ConnectorTypeCd { get; set; } = string.Empty;
    public string InterfaceTypeCd { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
