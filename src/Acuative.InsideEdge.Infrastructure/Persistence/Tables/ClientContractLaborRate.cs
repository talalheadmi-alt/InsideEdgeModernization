namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.cc_labor_rates (legacy table, all columns).</summary>
internal sealed class ClientContractLaborRate
{
    public byte DayId { get; set; }
    public byte HourId { get; set; }
    public int ClientId { get; set; }
    public string ContractCode { get; set; } = null!;
    public decimal StraightTimeRate { get; set; }
    public decimal MinimumBillingHours { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
