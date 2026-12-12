namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class ClientBusTypeDto
{
    public string BusTypeCd { get; set; } = string.Empty;
    public string BusTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
