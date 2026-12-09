namespace Acuative.InsideEdge.Infrastructure.Persistence.Legacy;

internal sealed class LegacyOperation
{
    public int OperationId { get; set; }
    public short? MenuId { get; set; }
    public string OperationName { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}
