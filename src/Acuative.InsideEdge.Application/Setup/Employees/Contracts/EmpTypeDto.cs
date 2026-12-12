namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class EmpTypeDto
{
    public string EmpTypeCd { get; set; } = string.Empty;
    public string EmpTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string ZoneReqInd { get; set; } = string.Empty;
    public string? DispatchZoneReqInd { get; set; }
}
