namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

internal sealed class Operation
{
    public int OperationId { get; set; }
    public short? MenuId { get; set; }
    public string OperationName { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public byte[] RowVersion { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
}
