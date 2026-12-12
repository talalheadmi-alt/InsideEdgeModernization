namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class ContractCoverageDto
{
    public string ContractCoverCd { get; set; } = string.Empty;
    public string ContractCoverageDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public string? ResponseTimeDesc { get; set; }
    public string? SpareDesc { get; set; }
    public string? LaborProvided { get; set; }
    public string? MonitoringInd { get; set; }
    public string? DepotInd { get; set; }
    public string ProdInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string? ResponseTimeCd { get; set; }
    public string? CoverageHrs { get; set; }
    public string? CoverageDays { get; set; }
    public string? TacSupport { get; set; }
    public string? SpareResponsibility { get; set; }
    public string? ManagedServiceInd { get; set; }
    public string? FieldServiceInd { get; set; }
    public string? SoftwareInd { get; set; }
    public string? RemoteMacInd { get; set; }
}
