namespace Acuative.InsideEdge.Application.Setup.Inventory.Contracts;

/// <summary>The fields create and update of a warehouse share (normalisation and the rule checks use them).</summary>
public interface IWarehouseRequest
{
    string? WhseLocation { get; set; }
    string? WhseDesc { get; set; }
    string? WhseAddr1 { get; set; }
    string? WhseAddr2 { get; set; }
    string? WhseCity { get; set; }
    string? WhseState { get; set; }
    string? WhseZip { get; set; }
    string? WhsePhoneNum { get; set; }
    string? WhseCountry { get; set; }
    string? ActiveInd { get; set; }
    int? ParentWhseId { get; set; }
    string? TestroomInd { get; set; }
    int? EmpId { get; set; }
    string? DepotInd { get; set; }
    string? Comments { get; set; }
}

public static class WarehouseText
{
    /// <summary>Legacy screen: description and location may not contain '&lt;' or '&gt;'.</summary>
    public const string NoAngleBrackets = "^[^<>]*$";
}
