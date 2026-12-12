namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;

public sealed class CommentTypeDto
{
    public string CommentTypeCd { get; set; } = string.Empty;
    public string CommentTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public string ProgramInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
