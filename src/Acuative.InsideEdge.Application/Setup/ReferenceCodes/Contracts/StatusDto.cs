namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;

public sealed class StatusDto
{
    public string StatusCd { get; set; } = string.Empty;
    public string StatusTypeInd { get; set; } = string.Empty;
    public string StatusDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string TableName { get; set; } = string.Empty;
    public int? SortOrder { get; set; }
}
