namespace Acuative.InsideEdge.Application.Setup.Geography.Contracts;

/// <summary>An active technician (active employee of type TECH): the columns of the legacy Employee combo.</summary>
public sealed record TechnicianOption(int EmployeeId, string EmployeeName, string? State, int? Zone);

/// <summary>
/// The legacy Assignment Option values. The country decides the caption and the legacy filter letter: State is
/// "By State" (S) for USA and "By Province" (P) for Canada, AreaCode is "By Area Code" (A or E), County is "By County"
/// (C, USA only), City is "By City" (T) for USA and "By Municipality" (M) for Canada, ZipCodeBlock is "By ZipCode Block" (Z).
/// </summary>
public static class ZipAssignmentOption
{
    public const string State = "state";
    public const string AreaCode = "areaCode";
    public const string County = "county";
    public const string City = "city";
    public const string ZipCodeBlock = "zipCodeBlock";
}

/// <summary>The columns the zip code grids sort by (an unknown value sorts by zip code).</summary>
public static class ZipCodeSort
{
    public const string Zip = "zip";
    public const string Zone = "zone";
    public const string Fips = "fips";
    public const string County = "county";
    public const string City = "city";
    public const string State = "state";
    public const string AreaCode = "areaCode";
    public const string EmployeeId = "employeeId";
    public const string EmployeeName = "employeeName";
}

/// <summary>
/// The selection of the legacy lists: the country, the Assignment Option, the states (several for By State, one for the
/// other options), the area codes, counties or cities of that state, or the From and Thru zip codes of a block.
/// </summary>
public sealed class ZipCodeFilter
{
    /// <summary>US or CA.</summary>
    public string? Country { get; set; }

    /// <summary>One of <see cref="ZipAssignmentOption"/>.</summary>
    public string? Option { get; set; }

    public IReadOnlyList<string>? States { get; set; }

    public IReadOnlyList<string>? AreaCodes { get; set; }

    public IReadOnlyList<string>? Counties { get; set; }

    public IReadOnlyList<string>? Cities { get; set; }

    public string? ZipFrom { get; set; }

    public string? ZipThru { get; set; }
}

/// <summary>
/// A zip code of the selected technician (legacy STR_ZIPCODE_US and STR_ZIPCODE_CA). USA rows have the fips and county,
/// Canada rows the municipality (city). Zone is fips.zone for USA and the technician's zone for Canada, as in the legacy grid.
/// </summary>
public sealed record AssignedZipCodeDto(
    string Zip,
    string State,
    string? Fips,
    string? County,
    string? City,
    string? AreaCode,
    int? Zone,
    int LastUpdateUserId,
    DateTime LastUpdateDate,
    byte[] RowVersion);

/// <summary>
/// A row of the Retrieve grid (legacy RETRIEVE_* queries): a zip code of the filter with the employee it is assigned
/// to, or no employee. Zone is the zone of that employee, as in the legacy grid.
/// </summary>
public sealed record ZipCodeCandidateDto(
    string Zip,
    string State,
    string? Fips,
    string? County,
    string? City,
    string? AreaCode,
    int? Zone,
    int? EmployeeId,
    string? EmployeeName);

/// <summary>The Retrieve of "Assign Zipcodes": the zip codes of the filter, paged and sorted on the server.</summary>
public sealed class SearchZipCodesRequest
{
    public ZipCodeFilter? Filter { get; set; }

    /// <summary>One of <see cref="ZipCodeSort"/>; zip by default.</summary>
    public string? Sort { get; set; }

    public bool Descending { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 50;
}

/// <summary>A ticked row of the Retrieve grid: the zip code and the employee the row showed (none when unassigned).</summary>
public sealed class ZipCodeSelection
{
    public string? Zip { get; set; }

    public string? State { get; set; }

    public string? Fips { get; set; }

    public int? EmployeeId { get; set; }
}

/// <summary>
/// Save of "Assign Zipcodes" (usp_TechnicianArea_i_u_zipcode): the ticked rows, or every zip code of the filter with
/// Select All. The zip code of a row of another employee moves to the technician; an unassigned zip code is added.
/// </summary>
public sealed class AssignZipCodesRequest
{
    /// <summary>The filter of the Retrieve; with ticked rows only its country is used.</summary>
    public ZipCodeFilter? Filter { get; set; }

    public bool SelectAll { get; set; }

    public IReadOnlyList<ZipCodeSelection>? ZipCodes { get; set; }
}

/// <summary>Save of "Reassign Zipcodes" (usp_TechnicianArea_u_ReAssignzipcode).</summary>
public sealed class ReassignZipCodesRequest
{
    /// <summary>The technician of the legacy "Reassign To" combo.</summary>
    public int? NewEmployeeId { get; set; }

    /// <summary>The rowVersion of a zip code of the technician, as read (the legacy concurrency check).</summary>
    public byte[]? RowVersion { get; set; }
}

/// <summary>Save of "Erase Entire Assignment" and "Erase Portion Of Assignment" (usp_TechnicianArea_u_Erasezipcode).</summary>
public sealed class EraseZipCodesRequest
{
    public bool EntireAssignment { get; set; }

    /// <summary>The portion to erase; with EntireAssignment only its country is used.</summary>
    public ZipCodeFilter? Filter { get; set; }
}

/// <summary>What a save changed: zip codes added to technicians, zip codes taken from other employees, zip codes erased.</summary>
public sealed record ZipAssignmentSaveResult(int Added, int Moved, int Removed);

/// <summary>A zip code no technician has (legacy v_UnAssignedUS and v_UnAssignedCA). Canada rows have no fips and zone.</summary>
public sealed record UnassignedZipCodeDto(string Zip, string State, string? Fips, int? Zone, string? AreaCode);

/// <summary>The Column values of the Unassigned Zip Code filter (USA: ZipCode, Zone, Fips, State, Area Code; Canada: ZipCode, Province, City, Area Code).</summary>
public static class UnassignedZipColumn
{
    public const string Zip = "zip";
    public const string Zone = "zone";
    public const string Fips = "fips";
    public const string State = "state";
    public const string AreaCode = "areaCode";
    public const string City = "city";
}

/// <summary>The Operator values of the Unassigned Zip Code filter (Equals, Greater Than, Less Than, &gt; Than or Equal, &lt; Than or Equal, Doesn't Equal).</summary>
public static class UnassignedZipOperator
{
    public const string Equal = "eq";
    public const string GreaterThan = "gt";
    public const string LessThan = "lt";
    public const string GreaterOrEqual = "ge";
    public const string LessOrEqual = "le";
    public const string NotEqual = "ne";
}

/// <summary>A row of the Unassigned Zip Code grid with the technician of its Assign column.</summary>
public sealed class UnassignedZipCodeAssignment
{
    public string? Zip { get; set; }

    public string? State { get; set; }

    public string? Fips { get; set; }

    public int? EmployeeId { get; set; }
}

/// <summary>Save of the Unassigned Zip Code popup: each zip code is added to the technician of its Assign column.</summary>
public sealed class AssignUnassignedZipCodesRequest
{
    public string? Country { get; set; }

    public IReadOnlyList<UnassignedZipCodeAssignment>? ZipCodes { get; set; }
}

/// <summary>The signed-in user's level of the Unassigned Zip popup (legacy sub-form permission btnUnasszip): None, View or Update.</summary>
public sealed record ZipAssignmentOptions(string UnassignedZipCodePermission);
