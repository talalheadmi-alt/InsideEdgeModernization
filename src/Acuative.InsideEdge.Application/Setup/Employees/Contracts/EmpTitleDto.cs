namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class EmpTitleDto
{
    public string EmpTitleCd { get; set; } = string.Empty;
    public string EmpTitleDesc { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string ActiveInd { get; set; } = string.Empty;
}
