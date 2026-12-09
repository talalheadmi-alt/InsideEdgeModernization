namespace Acuative.InsideEdge.Infrastructure.Persistence.Legacy;

internal sealed class LegacyRoleOperationPermission
{
    public short RoleId { get; set; }
    public int OperationId { get; set; }
    public string PermissionInd { get; set; } = "N";
}
