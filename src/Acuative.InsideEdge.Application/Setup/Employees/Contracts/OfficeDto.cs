namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class OfficeDto
{
    public string OfficeCd { get; set; } = string.Empty;
    public short OfficeLocation { get; set; }
    public string OfficeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public string? GlDeptCd { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public int? ParentWhseId { get; set; }
    public string? OfficeAddr1 { get; set; }
    public string? OfficeAddr2 { get; set; }
    public string? OfficeCity { get; set; }
    public string? OfficeState { get; set; }
    public string? OfficeZip { get; set; }
    public string? OfficeCountry { get; set; }
    public string? OfficePhone { get; set; }
    public string? OfficeFax { get; set; }
    public string? OfficeTaxReg { get; set; }
    public string? RemitName { get; set; }
    public string? RemitAddress1 { get; set; }
    public string? RemitAddress2 { get; set; }
    public string? RemitCity { get; set; }
    public string? RemitState { get; set; }
    public string? RemitZip { get; set; }
    public string? RemitCountry { get; set; }
    public string? RemitPhone { get; set; }
    public string? RemitFax { get; set; }
    public string? RemitAttn { get; set; }
    public string? RemitEmail { get; set; }
    public string? ServiceRepPhone { get; set; }
    public string? VendorInstructions { get; set; }
    public string? VndrPoAcctngCd { get; set; }
    public string? DefaultCurrency { get; set; }
    public string? OfficeName { get; set; }
}
