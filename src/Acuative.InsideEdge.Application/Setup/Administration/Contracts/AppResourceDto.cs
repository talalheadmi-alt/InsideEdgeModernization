namespace Acuative.InsideEdge.Application.Setup.Administration.Contracts;

public sealed class AppResourceDto
{
    public int ResourceId { get; set; }
    public short AppId { get; set; }
    public short GroupId { get; set; }
    public string ResourceName { get; set; } = string.Empty;
    public string? VarcharValue { get; set; }
    public string? TextValue { get; set; }
    public string? DevComments { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
