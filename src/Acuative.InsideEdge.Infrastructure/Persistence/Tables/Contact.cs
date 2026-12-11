namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.contact (legacy table, all columns).</summary>
internal sealed class Contact
{
    public int ContactId { get; set; }
    public string? ContactName { get; set; }
    public string ContactCountry { get; set; } = null!;
    public string? ContactAddress1 { get; set; }
    public string ContactTypeCode { get; set; } = null!;
    public string? ContactAddress2 { get; set; }
    public string? ContactCity { get; set; }
    public string? ContactState { get; set; }
    public string? ContactZip { get; set; }
    public string? ContactEmailAddress { get; set; }
    public string? TitleDescription { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string? ContactFirstName { get; set; }
    public string? ContactLastName { get; set; }
    public string? VendorUserId { get; set; }
    public string? ActiveIndicator { get; set; }
    public string? ContactEmailAddressExternal { get; set; }
}
