using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class CreateProdInvTypeRequest
{
    [Required, StringLength(3)]
    public string? ProdInvTypeCd { get; set; }

    [Required, StringLength(35)]
    public string? ProdInvTypeDesc { get; set; }
}
