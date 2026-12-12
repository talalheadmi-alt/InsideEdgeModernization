using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class UpdateProdInvTypeRequest
{
    [Required, StringLength(35)]
    public string? ProdInvTypeDesc { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
