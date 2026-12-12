namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class ClientAcctTypeDto
{
    public string AcctTypeCd { get; set; } = string.Empty;
    public string AcctTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string? GlAcctTypeCd { get; set; }
}
