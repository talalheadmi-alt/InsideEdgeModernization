using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;

public sealed class UpdateStatusRequest
{
    [Required, StringLength(35)]
    public string? StatusDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required, StringLength(30)]
    public string? TableName { get; set; }

    public int? SortOrder { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
