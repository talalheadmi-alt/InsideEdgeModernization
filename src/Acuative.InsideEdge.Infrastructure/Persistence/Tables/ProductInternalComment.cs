namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.prod_int_comments (legacy table, all columns).</summary>
internal sealed class ProductInternalComment
{
    public string ProductId { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public DateTime CommentDateTime { get; set; }
    public string? CommentTypeCode { get; set; }
    public string Comments { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
