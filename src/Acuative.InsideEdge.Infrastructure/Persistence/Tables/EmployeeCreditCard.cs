namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_credit (legacy table, all columns).</summary>
internal sealed class EmployeeCreditCard
{
    public string CreditCardTypeCode { get; set; } = null!;
    public string CreditCardNumber { get; set; } = null!;
    public int EmployeeId { get; set; }
    public DateTime ExpireDate { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
