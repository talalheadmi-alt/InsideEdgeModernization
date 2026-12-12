namespace Acuative.InsideEdge.Domain.Setup.Administration;

public sealed class AppResource : SetupEntity
{
    public int ResourceId { get; set; }
    public short AppId { get; set; }
    public short GroupId { get; set; }
    public string ResourceName { get; set; } = string.Empty;
    public string? VarcharValue { get; set; }
    public string? TextValue { get; set; }
    public string? DevComments { get; set; }
}
