using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;

public sealed class CreateStatusRequest
{
    [Required, StringLength(3)]
    public string? StatusCd { get; set; }

    [Required, StringLength(5)]
    public string? StatusTypeInd { get; set; }

    [Required, StringLength(35)]
    public string? StatusDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required, StringLength(30)]
    public string? TableName { get; set; }

    public int? SortOrder { get; set; }
}
