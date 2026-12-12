namespace Acuative.InsideEdge.Application.Setup.Administration.Contracts;

public sealed class EmailDto
{
    public short EmailId { get; set; }
    public string EmailResourceName { get; set; } = string.Empty;
    public string EmailFrom { get; set; } = string.Empty;
    public string EmailTo { get; set; } = string.Empty;
    public string? EmailCc { get; set; }
    public string? EmailSubject { get; set; }
    public string EmailBody { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public string? EmailBcc { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
    public string? MimeType { get; set; }
}
