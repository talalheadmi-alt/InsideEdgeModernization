namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class EmpSkillSetDto
{
    public string EmpSkillCd { get; set; } = string.Empty;
    public string EmpSkillDesc { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string ActiveInd { get; set; } = string.Empty;
}
