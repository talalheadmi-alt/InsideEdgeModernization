namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class EquipMountingDto
{
    public string EquipMountingCd { get; set; } = string.Empty;
    public string EquipMountingDesc { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
