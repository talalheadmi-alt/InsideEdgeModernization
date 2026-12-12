using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class CreateOfficeRequest
{
    [Required, StringLength(3)]
    public string? OfficeCd { get; set; }

    [Required]
    public short? OfficeLocation { get; set; }

    [Required, StringLength(35)]
    public string? OfficeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [StringLength(3)]
    public string? GlDeptCd { get; set; }

    public int? ParentWhseId { get; set; }

    [StringLength(100)]
    public string? OfficeAddr1 { get; set; }

    [StringLength(100)]
    public string? OfficeAddr2 { get; set; }

    [StringLength(35)]
    public string? OfficeCity { get; set; }

    [StringLength(3)]
    public string? OfficeState { get; set; }

    [StringLength(9)]
    public string? OfficeZip { get; set; }

    [StringLength(3)]
    public string? OfficeCountry { get; set; }

    [StringLength(20)]
    public string? OfficePhone { get; set; }

    [StringLength(20)]
    public string? OfficeFax { get; set; }

    [StringLength(20)]
    public string? OfficeTaxReg { get; set; }

    [StringLength(30)]
    public string? RemitName { get; set; }

    [StringLength(100)]
    public string? RemitAddress1 { get; set; }

    [StringLength(100)]
    public string? RemitAddress2 { get; set; }

    [StringLength(35)]
    public string? RemitCity { get; set; }

    [StringLength(3)]
    public string? RemitState { get; set; }

    [StringLength(9)]
    public string? RemitZip { get; set; }

    [StringLength(3)]
    public string? RemitCountry { get; set; }

    [StringLength(20)]
    public string? RemitPhone { get; set; }

    [StringLength(20)]
    public string? RemitFax { get; set; }

    [StringLength(30)]
    public string? RemitAttn { get; set; }

    [StringLength(50)]
    public string? RemitEmail { get; set; }

    [StringLength(20)]
    public string? ServiceRepPhone { get; set; }

    public string? VendorInstructions { get; set; }

    [StringLength(3)]
    public string? VndrPoAcctngCd { get; set; }

    [StringLength(3)]
    public string? DefaultCurrency { get; set; }

    [StringLength(50)]
    public string? OfficeName { get; set; }
}
