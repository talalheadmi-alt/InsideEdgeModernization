using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;

public sealed class UpdateReasonCodeRequest
{
    [Required, StringLength(35)]
    public string? ReasonDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required, StringLength(1)]
    public string? CommentsReqInd { get; set; }

    [StringLength(3)]
    public string? ReasonCdCategory { get; set; }

    [StringLength(3)]
    public string? ReasonCdSubcategory { get; set; }

    public int? ClientId { get; set; }

    [StringLength(18)]
    public string? ContractCd { get; set; }

    [StringLength(28)]
    public string? ClientUid { get; set; }

    public int? SortOrder { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
