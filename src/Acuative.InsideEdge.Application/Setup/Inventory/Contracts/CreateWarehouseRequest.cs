using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Resources;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Contracts;

/// <summary>New warehouse. The id is an identity column. Text is trimmed and upper-cased like the legacy screen.</summary>
public sealed class CreateWarehouseRequest : IWarehouseRequest
{
    [Required, StringLength(30)]
    [RegularExpression(WarehouseText.NoAngleBrackets, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.AngleBracketsNotAllowed))]
    public string? WhseLocation { get; set; }

    [Required, StringLength(65)]
    [RegularExpression(WarehouseText.NoAngleBrackets, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.AngleBracketsNotAllowed))]
    public string? WhseDesc { get; set; }

    [StringLength(100)]
    public string? WhseAddr1 { get; set; }

    [StringLength(100)]
    public string? WhseAddr2 { get; set; }

    [StringLength(35)]
    public string? WhseCity { get; set; }

    [StringLength(3)]
    public string? WhseState { get; set; }

    [Required, StringLength(9)]
    public string? WhseZip { get; set; }

    [Required, StringLength(20)]
    public string? WhsePhoneNum { get; set; }

    [Required, StringLength(3)]
    public string? WhseCountry { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    public int? ParentWhseId { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? TestroomInd { get; set; }

    public int? EmpId { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? DepotInd { get; set; }

    [StringLength(500)]
    public string? Comments { get; set; }
}
