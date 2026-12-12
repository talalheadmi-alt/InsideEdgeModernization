namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class DepartmentDto
{
    public string DeptId { get; set; } = string.Empty;
    public string DeptDesc { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string ActiveInd { get; set; } = string.Empty;
}
