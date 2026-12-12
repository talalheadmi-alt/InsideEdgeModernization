using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;

public sealed class UpdateCommentTypeRequest
{
    [Required, StringLength(35)]
    public string? CommentTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required, StringLength(3)]
    public string? ProgramInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
