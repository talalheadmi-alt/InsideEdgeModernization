using System.ComponentModel.DataAnnotations.Schema;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Contracts;

public sealed class WhseBinDto
{
    public int WhseId { get; set; }
    public string Rack { get; set; } = string.Empty;
    public byte Upright { get; set; }
    public string Shelf { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string ActiveInd { get; set; } = string.Empty;

    /// <summary>"{emp_id} - {Last}, {First}" of <see cref="LastUpdateUserId"/> (read-only; filled by the read repository).</summary>
    [NotMapped]
    public string? LastUpdateUserName { get; set; }
}

/// <summary>A row of dbo.bin: a valid (rack, upright, shelf) for a warehouse bin.</summary>
public sealed record BinLocationOption(string Rack, byte Upright, string Shelf);
