using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Sites;

/// <summary>dbo.client_site_type: a site type a Cherwell client (client_id, client_uid) may use (legacy ClientSiteInfo).</summary>
public sealed class ClientSiteType : SetupEntity
{
    public int ClientId { get; set; }

    public string ClientUid { get; set; } = string.Empty;

    public string SiteTypeCd { get; set; } = string.Empty;

    public string ActiveInd { get; set; } = ActiveFlag.Yes;

    /// <summary>'Y' on the one default site type of the client.</summary>
    public string DefaultInd { get; set; } = ActiveFlag.No;
}
