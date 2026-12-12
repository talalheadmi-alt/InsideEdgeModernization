using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Acuative.InsideEdge.Application.Common.Resources;

namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

/// <summary>One manufacturer. [NotMapped] properties are display values filled by the read repository.</summary>
public sealed class ManufacturerDto
{
    public int ManufId { get; set; }

    public string ManufName { get; set; } = string.Empty;

    public string ManufShortName { get; set; } = string.Empty;

    public string? ManufAddr1 { get; set; }

    public string? ManufAddr2 { get; set; }

    public string? ManufCity { get; set; }

    public string? ManufState { get; set; }

    public string? ManufZip { get; set; }

    public string ManufPhoneNum { get; set; } = string.Empty;

    public string? ManufPhoneExt { get; set; }

    public string ManufCountry { get; set; } = string.Empty;

    public string? GlManufCd { get; set; }

    public string ActiveInd { get; set; } = string.Empty;

    public string AllowCodeoffInd { get; set; } = string.Empty;

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public byte[] RowVersion { get; set; } = [];

    /// <summary>"{emp_id} - {Last}, {First}" of <see cref="LastUpdateUserId"/> (only the id when the employee is unknown).</summary>
    [NotMapped]
    public string? LastUpdateUserName { get; set; }
}

/// <summary>The fields create and update of a manufacturer share (normalisation uses them).</summary>
public interface IManufacturerRequest
{
    string? ManufName { get; set; }

    string? ManufShortName { get; set; }

    string? ManufAddr1 { get; set; }

    string? ManufAddr2 { get; set; }

    string? ManufCity { get; set; }

    string? ManufState { get; set; }

    string? ManufZip { get; set; }

    string? ManufPhoneNum { get; set; }

    string? ManufPhoneExt { get; set; }

    string? ManufCountry { get; set; }

    string? GlManufCd { get; set; }

    string? ActiveInd { get; set; }
}

public static class ManufacturerText
{
    /// <summary>Legacy screen: "Two Characters GL Manufacturer Code" (numeric text box, max length 2, exactly 2 characters).</summary>
    public const string GlManufCodePattern = "^[0-9]{2}$";

    /// <summary>Legacy screen: the extension is a numeric text box.</summary>
    public const string DigitsOnly = "^[0-9]*$";
}

/// <summary>New manufacturer. The id is an identity column. Text is trimmed and upper-cased like the legacy screen.</summary>
public sealed class CreateManufacturerRequest : IManufacturerRequest
{
    [Required, StringLength(35)]
    public string? ManufName { get; set; }

    [Required, StringLength(8)]
    public string? ManufShortName { get; set; }

    [StringLength(100)]
    public string? ManufAddr1 { get; set; }

    [StringLength(100)]
    public string? ManufAddr2 { get; set; }

    [StringLength(35)]
    public string? ManufCity { get; set; }

    [StringLength(3)]
    public string? ManufState { get; set; }

    [Required, StringLength(9)]
    public string? ManufZip { get; set; }

    [Required, StringLength(20)]
    public string? ManufPhoneNum { get; set; }

    [StringLength(10)]
    [RegularExpression(ManufacturerText.DigitsOnly, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.DigitsOnly))]
    public string? ManufPhoneExt { get; set; }

    [Required, StringLength(3)]
    public string? ManufCountry { get; set; }

    [Required, StringLength(2)]
    [RegularExpression(ManufacturerText.GlManufCodePattern, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ManufacturerGlCodeInvalid))]
    public string? GlManufCd { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}

/// <summary>Changes to a manufacturer (the id is in the route). Send the rowVersion you read.</summary>
public sealed class UpdateManufacturerRequest : IManufacturerRequest
{
    [Required, StringLength(35)]
    public string? ManufName { get; set; }

    [Required, StringLength(8)]
    public string? ManufShortName { get; set; }

    [StringLength(100)]
    public string? ManufAddr1 { get; set; }

    [StringLength(100)]
    public string? ManufAddr2 { get; set; }

    [StringLength(35)]
    public string? ManufCity { get; set; }

    [StringLength(3)]
    public string? ManufState { get; set; }

    [Required, StringLength(9)]
    public string? ManufZip { get; set; }

    [Required, StringLength(20)]
    public string? ManufPhoneNum { get; set; }

    [StringLength(10)]
    [RegularExpression(ManufacturerText.DigitsOnly, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.DigitsOnly))]
    public string? ManufPhoneExt { get; set; }

    [Required, StringLength(3)]
    public string? ManufCountry { get; set; }

    [Required, StringLength(2)]
    [RegularExpression(ManufacturerText.GlManufCodePattern, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ManufacturerGlCodeInvalid))]
    public string? GlManufCd { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
