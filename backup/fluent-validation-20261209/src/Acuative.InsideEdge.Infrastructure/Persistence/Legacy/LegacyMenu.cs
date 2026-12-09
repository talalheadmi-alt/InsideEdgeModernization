namespace Acuative.InsideEdge.Infrastructure.Persistence.Legacy;

internal sealed class LegacyMenu
{
    public short MenuId { get; set; }
    public short? ParentMenuId { get; set; }
    public string MenuName { get; set; } = string.Empty;
    public string DisplayMenuName { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string DisplayInd { get; set; } = "Y";
}
