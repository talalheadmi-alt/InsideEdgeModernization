using System.ComponentModel.DataAnnotations.Schema;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.Application.Setup.Labor.Contracts;

/// <summary>One labor code (dbo.labor). [NotMapped] properties are display values filled by the read repository.</summary>
public sealed class LaborCodeDto
{
    public string LaborCd { get; set; } = string.Empty;

    public string LaborTypeCd { get; set; } = string.Empty;

    public string LaborDesc { get; set; } = string.Empty;

    public decimal? ListPrice { get; set; }

    public string ActiveInd { get; set; } = string.Empty;

    public short? NumOfTrips { get; set; }

    public decimal? Etc { get; set; }

    public string? Comments { get; set; }

    public string? CommonInd { get; set; }

    public string? LaborClassCd { get; set; }

    public string? RestrictedInd { get; set; }

    public string? TaxCdType { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public byte[] RowVersion { get; set; } = [];

    /// <summary>Description of <see cref="LaborTypeCd"/>.</summary>
    [NotMapped]
    public string? LaborTypeDesc { get; set; }

    /// <summary>Description of <see cref="LaborClassCd"/>.</summary>
    [NotMapped]
    public string? LaborClassDesc { get; set; }

    /// <summary>Description of <see cref="TaxCdType"/> (tax_code_type).</summary>
    [NotMapped]
    public string? TaxCdTypeDesc { get; set; }

    /// <summary>"{emp_id} - {Last}, {First}" of <see cref="LastUpdateUserId"/> (only the id when the employee is unknown).</summary>
    [NotMapped]
    public string? LastUpdateUserName { get; set; }
}

/// <summary>A row of the Labor Codes list: the labor code with the descriptions of its type and class.</summary>
public sealed class LaborCodeListItem
{
    public string LaborCd { get; set; } = string.Empty;

    public string LaborDesc { get; set; } = string.Empty;

    public string LaborTypeCd { get; set; } = string.Empty;

    public string? LaborTypeDesc { get; set; }

    public string? LaborClassCd { get; set; }

    public string? LaborClassDesc { get; set; }

    public string? TaxCdType { get; set; }

    public decimal? ListPrice { get; set; }

    public decimal? Etc { get; set; }

    public short? NumOfTrips { get; set; }

    public string ActiveInd { get; set; } = string.Empty;

    public string? CommonInd { get; set; }

    public string? RestrictedInd { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public string? LastUpdateUserName { get; set; }
}

/// <summary>The fields create and update of a labor code share (normalisation and the save checks use them).</summary>
public interface ILaborCodeRequest
{
    string? LaborDesc { get; set; }

    string? LaborTypeCd { get; set; }

    string? LaborClassCd { get; set; }

    string? TaxCdType { get; set; }

    decimal? ListPrice { get; set; }

    decimal? Etc { get; set; }

    short? NumOfTrips { get; set; }

    string? Comments { get; set; }

    string? CommonInd { get; set; }

    string? RestrictedInd { get; set; }

    string? ActiveInd { get; set; }
}

/// <summary>
/// New labor code. Text is trimmed and upper-cased like the legacy text boxes; a blank List Price, ETC or Number of
/// Trips is saved as 0 and Active is checked on a new record (legacy SaveLabor and ControlVisible).
/// </summary>
public sealed class CreateLaborCodeRequest : ILaborCodeRequest
{
    public string? LaborCd { get; set; }

    public string? LaborDesc { get; set; }

    public string? LaborTypeCd { get; set; }

    public string? LaborClassCd { get; set; }

    public string? TaxCdType { get; set; }

    public decimal? ListPrice { get; set; }

    public decimal? Etc { get; set; }

    public short? NumOfTrips { get; set; }

    public string? Comments { get; set; }

    public string? CommonInd { get; set; }

    public string? RestrictedInd { get; set; }

    public string? ActiveInd { get; set; }
}

/// <summary>Changes to a labor code (the code is the key and cannot change). Send the rowVersion you read.</summary>
public sealed class UpdateLaborCodeRequest : ILaborCodeRequest
{
    public string? LaborDesc { get; set; }

    public string? LaborTypeCd { get; set; }

    public string? LaborClassCd { get; set; }

    public string? TaxCdType { get; set; }

    public decimal? ListPrice { get; set; }

    public decimal? Etc { get; set; }

    public short? NumOfTrips { get; set; }

    public string? Comments { get; set; }

    public string? CommonInd { get; set; }

    public string? RestrictedInd { get; set; }

    public string? ActiveInd { get; set; }

    public byte[]? RowVersion { get; set; }
}

public static class LaborCodeText
{
    public const int CodeMaxLength = 24;
    public const int DescriptionMaxLength = 80;
    public const int CommentsMaxLength = 255;
    public const int TaxCodeMaxLength = 20;
    public const int TypeOrClassMaxLength = 3;
    public const int SearchMaxLength = 80;
    public const int TripsMax = 99;

    /// <summary>
    /// Legacy txtLaborCode: its InvalidChars (and RemoveSpecialChar OtherIdCd) remove every other printable character,
    /// so a code has letters, digits, spaces, '-', '.' and '_' only.
    /// </summary>
    public const string CodePattern = "^[A-Za-z0-9 ._-]+$";

    /// <summary>Legacy search control "Labor CD": codes that start with the text, ordered by code.</summary>
    public const string SearchByCode = "code";

    /// <summary>Legacy search control "Labor Desc": descriptions that start with the text, ordered by description.</summary>
    public const string SearchByDescription = "description";

    /// <summary>Legacy search control "Labor Class Code" and its LaborClassWindow: the codes of one labor class.</summary>
    public const string SearchByClass = "class";

    public static IReadOnlyList<string> SearchModes { get; } = [SearchByCode, SearchByDescription, SearchByClass];

    /// <summary>The list fields the search can sort by (camelCase, as the portal sends them).</summary>
    public static IReadOnlyList<string> SortFields { get; } =
    [
        "laborCd", "laborDesc", "laborTypeDesc", "laborClassDesc", "taxCdType", "listPrice", "etc", "numOfTrips",
        "activeInd", "commonInd", "restrictedInd", "lastUpdateDt",
    ];
}

/// <summary>A search of the Labor Codes list (validated and normalised by the service).</summary>
public sealed record LaborCodeSearch
{
    public string SearchBy { get; init; } = LaborCodeText.SearchByCode;

    /// <summary>First letters of the code or the description (search modes "code" and "description").</summary>
    public string? Text { get; init; }

    /// <summary>The labor class (search mode "class").</summary>
    public string? LaborClassCd { get; init; }

    public bool ActiveOnly { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = PageRequest.DefaultPageSize;

    /// <summary>One of <see cref="LaborCodeText.SortFields"/>, or null for the order of the search mode.</summary>
    public string? SortBy { get; init; }

    public bool Descending { get; init; }

    public int Skip => (Math.Max(1, Page) - 1) * PageSize;
}

/// <summary>An active labor type or labor class of the dropdowns.</summary>
public sealed record LaborCodeOption(string Code, string Description);

/// <summary>An active tax code of the Tax Code dropdown: the tax code type (saved), its accounting code and description.</summary>
public sealed record LaborTaxCodeOption(string TaxCdType, string TaxCd, string? TaxCdTypeDesc);

/// <summary>What the user may do on the screen besides View/Update: the legacy sub-form permission "labor rates" (Update, View or None).</summary>
public sealed record LaborCodeScreenOptions(string LaborRatesPermission);
