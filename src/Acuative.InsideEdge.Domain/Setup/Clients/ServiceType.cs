using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Clients;

public sealed class ServiceType : SetupEntity, IHasActiveFlag
{
    public string ServiceTypeCd { get; set; } = string.Empty;
    public string ServiceTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string CommonInd { get; set; } = string.Empty;
    public string ReportableInd { get; set; } = string.Empty;
    public string MaintInd { get; set; } = string.Empty;
    public string? GlServiceCd { get; set; }
    public string TktTypeInd { get; set; } = string.Empty;
    public string AutoRmaInd { get; set; } = "N";
    public string StagingInd { get; set; } = "N";
    public string MaintResponseInd { get; set; } = string.Empty;
    public string EmpOrderInd { get; set; } = string.Empty;
    public string VndrOrderInd { get; set; } = string.Empty;
    public string ClientOrderInd { get; set; } = string.Empty;
    public string? EngineeringInd { get; set; }
    public string BillableInd { get; set; } = "Y";
    public string St360ValidInd { get; set; } = "Y";
    public int St360BaseValue { get; set; } = 0;
    public int St360MaxValue { get; set; } = 0;
    public short St360AgingFactor { get; set; } = 0;
    public string InternalTktInd { get; set; } = "N";
    public string CoordInd { get; set; } = "N";
    public string? TaxCdType { get; set; }
    public bool ClientPortalUpdateTkt { get; set; } = true;
    public string? CommentTypePrefix { get; set; }
    public string ImplInd { get; set; } = "N";
    public string? ServiceTypeName { get; set; }
    public string RemoteImplInd { get; set; } = "N";
    public string AllowDispatchInd { get; set; } = "Y";
    public string AllowRemoteInd { get; set; } = "Y";
    public string? DefOrderLaborTypeCd { get; set; }
}
