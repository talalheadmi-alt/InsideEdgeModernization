using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Administration.Contracts;

public sealed class UpdateAppResourceRequest
{
    [Required]
    public short? AppId { get; set; }

    [Required]
    public short? GroupId { get; set; }

    [Required, StringLength(50)]
    public string? ResourceName { get; set; }

    [StringLength(255)]
    public string? VarcharValue { get; set; }

    public string? TextValue { get; set; }

    public string? DevComments { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
