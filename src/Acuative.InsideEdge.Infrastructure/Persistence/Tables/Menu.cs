namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

internal sealed class Menu
{
    public short MenuId { get; set; }
    public short? ParentMenuId { get; set; }
    public string MenuName { get; set; } = string.Empty;
    public string DisplayMenuName { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string DisplayInd { get; set; } = "Y";
    public string? MenuDescription { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
}
