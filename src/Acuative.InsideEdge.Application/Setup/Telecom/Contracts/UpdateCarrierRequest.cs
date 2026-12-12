using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class UpdateCarrierRequest
{
    [Required, StringLength(30)]
    public string? CarrierName { get; set; }

    [Required, StringLength(3)]
    public string? CarrierCountry { get; set; }

    [StringLength(100)]
    public string? CarrierAddr1 { get; set; }

    [StringLength(100)]
    public string? CarrierAddr2 { get; set; }

    [StringLength(35)]
    public string? CarrierCity { get; set; }

    [StringLength(3)]
    public string? CarrierState { get; set; }

    [StringLength(9)]
    public string? CarrierZip { get; set; }

    [StringLength(20)]
    public string? CarrierPhoneNum { get; set; }

    [StringLength(10)]
    public string? CarrierPhoneExt { get; set; }

    [StringLength(100)]
    public string? TextMsgAddr { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
