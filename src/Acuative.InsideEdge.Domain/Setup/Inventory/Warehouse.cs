using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Inventory;

/// <summary>dbo.warehouse: a parent warehouse, a sub-warehouse (test room) or an employee (depot) warehouse.</summary>
public sealed class Warehouse : SetupEntity, IHasActiveFlag
{
    public int WhseId { get; set; }
    public string WhseLocation { get; set; } = string.Empty;
    public string WhseDesc { get; set; } = string.Empty;
    public string? WhseAddr1 { get; set; }
    public string? WhseAddr2 { get; set; }
    public string? WhseCity { get; set; }
    public string? WhseState { get; set; }
    public string? WhseZip { get; set; }
    public string WhsePhoneNum { get; set; } = string.Empty;
    public string WhseCountry { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public int? ParentWhseId { get; set; }
    public string TestroomInd { get; set; } = "N";
    public int? EmpId { get; set; }
    public string DepotInd { get; set; } = "N";
    public string? Comments { get; set; }
}
