namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.v_trucks (legacy view, all columns).</summary>
internal sealed class TruckView
{
    public int TruckId { get; set; }
    public string? Vin { get; set; }
    public string? KeyNumber { get; set; }
    public short? Year { get; set; }
    public string? Make { get; set; }
    public string? Model { get; set; }
    public short? CapNumber { get; set; }
    public string? LicensePlateNumber { get; set; }
    public string? RegistrationNumber { get; set; }
    public DateTime? RegistrationExpireDate { get; set; }
    public int? Mileage { get; set; }
    public string? Condition { get; set; }
    public string AirConditioningIndicator { get; set; } = null!;
    public string? Comments { get; set; }
    public string ActiveIndicator { get; set; } = null!;
    public short? AssignedTruckNumber { get; set; }
    public string? WexcardNumber { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public bool GpsEnabled { get; set; }
}
