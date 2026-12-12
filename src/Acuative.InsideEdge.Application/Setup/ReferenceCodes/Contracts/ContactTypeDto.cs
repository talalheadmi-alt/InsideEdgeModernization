namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;

public sealed class ContactTypeDto
{
    public string ContactTypeCd { get; set; } = string.Empty;
    public string ContactTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
