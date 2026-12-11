namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.contact_phone_num (legacy table, all columns).</summary>
internal sealed class ContactPhone
{
    public int ContactPhoneNumberId { get; set; }
    public int ContactId { get; set; }
    public string ContactPhoneNumber { get; set; } = null!;
    public string ContactPhoneTypeIndicator { get; set; } = null!;
    public string? ContactPhoneExtension { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
