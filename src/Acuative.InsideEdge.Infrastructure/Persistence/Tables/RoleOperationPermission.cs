namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

internal sealed class RoleOperationPermission
{
    public short RoleId { get; set; }
    public int OperationId { get; set; }
    public string PermissionInd { get; set; } = "N";
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
