namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class ServiceTypeDto
{
    public string ServiceTypeCd { get; set; } = string.Empty;
    public string ServiceTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public string CommonInd { get; set; } = string.Empty;
    public string ReportableInd { get; set; } = string.Empty;
    public string MaintInd { get; set; } = string.Empty;
    public string? GlServiceCd { get; set; }
    public string TktTypeInd { get; set; } = string.Empty;
    public string AutoRmaInd { get; set; } = string.Empty;
    public string StagingInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string MaintResponseInd { get; set; } = string.Empty;
    public string EmpOrderInd { get; set; } = string.Empty;
    public string VndrOrderInd { get; set; } = string.Empty;
    public string ClientOrderInd { get; set; } = string.Empty;
    public string? EngineeringInd { get; set; }
    public string BillableInd { get; set; } = string.Empty;
    public string St360ValidInd { get; set; } = string.Empty;
    public int St360BaseValue { get; set; }
    public int St360MaxValue { get; set; }
    public short St360AgingFactor { get; set; }
    public string InternalTktInd { get; set; } = string.Empty;
    public string CoordInd { get; set; } = string.Empty;
    public string? TaxCdType { get; set; }
    public bool ClientPortalUpdateTkt { get; set; }
    public string? CommentTypePrefix { get; set; }
    public string ImplInd { get; set; } = string.Empty;
    public string? ServiceTypeName { get; set; }
    public string RemoteImplInd { get; set; } = string.Empty;
    public string AllowDispatchInd { get; set; } = string.Empty;
    public string AllowRemoteInd { get; set; } = string.Empty;
    public string? DefOrderLaborTypeCd { get; set; }
}
