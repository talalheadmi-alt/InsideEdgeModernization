using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Administration;

public sealed class Email : SetupEntity, IHasActiveFlag
{
    public short EmailId { get; set; }
    public string EmailResourceName { get; set; } = string.Empty;
    public string EmailFrom { get; set; } = string.Empty;
    public string EmailTo { get; set; } = string.Empty;
    public string? EmailCc { get; set; }
    public string? EmailSubject { get; set; }
    public string EmailBody { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public string? EmailBcc { get; set; }
    public string ActiveInd { get; set; } = "Y";
    public string? MimeType { get; set; }
}
