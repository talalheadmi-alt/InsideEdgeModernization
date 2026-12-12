using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Sites;

/// <summary>dbo.client_site_status: a site status a Cherwell client (client_id, client_uid) may use (legacy ClientSiteInfo).</summary>
public sealed class ClientSiteStatus : SetupEntity
{
    /// <summary>status_type_ind of every row the legacy screen writes.</summary>
    public const string SiteStatusType = "SITE";

    public int ClientId { get; set; }

    public string ClientUid { get; set; } = string.Empty;

    public string StatusCd { get; set; } = string.Empty;

    public string StatusTypeInd { get; set; } = SiteStatusType;

    public string ActiveInd { get; set; } = ActiveFlag.Yes;

    /// <summary>'Y' on the one default status of the client.</summary>
    public string DefaultInd { get; set; } = ActiveFlag.No;
}
