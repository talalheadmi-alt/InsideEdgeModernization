namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.role (legacy table, all columns).</summary>
internal sealed class Role
{
    public short RoleId { get; set; }
    public string RoleName { get; set; } = null!;
    public string? RoleDescription { get; set; }
    public string? Comments { get; set; }
    public string ActiveIndicator { get; set; } = null!;
    public byte[] RowVersion { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
}
