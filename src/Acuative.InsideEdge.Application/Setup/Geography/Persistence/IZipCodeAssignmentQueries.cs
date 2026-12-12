using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.Application.Setup.Geography.Persistence;

/// <summary>
/// A checked filter of the Zip Code Assignment screen: the country (US or CA), the option (<see cref="ZipAssignmentOption"/>),
/// upper-case states and the values of the option. ZipFrom and ZipThru are zip codes without separators.
/// </summary>
public sealed record ZipCodeCriteria(
    string Country,
    string Option,
    IReadOnlyList<string> States,
    IReadOnlyList<string> AreaCodes,
    IReadOnlyList<string> Counties,
    IReadOnlyList<string> Cities,
    string? ZipFrom,
    string? ZipThru)
{
    public bool IsUnitedStates => Country == "US";
}

/// <summary>A checked filter of the Unassigned Zip Code popup; Column, Operator and Value are null for "All Column".</summary>
public sealed record UnassignedZipCriteria(string Country, string? Column, string? Operator, string? Value);

/// <summary>A zip code row: the zip code, its state and fips, and an employee (the one it was read with, or the one to give it to).</summary>
public sealed record ZipCodeRow(string Zip, string State, string? Fips, int? EmployeeId);

public enum ZipWriteStatus
{
    Done = 0,

    /// <summary>The employee has no zip codes.</summary>
    NothingAssigned = 1,

    /// <summary>A row changed since it was read (the legacy concurrency error 50010 or the emp_zip key).</summary>
    Changed = 2,

    /// <summary>A zip code is not in the zip code table of the country (Zip and State tell which).</summary>
    UnknownZipCode = 3
}

public sealed record ZipWriteOutcome(ZipWriteStatus Status, int Added, int Moved, string? Zip = null, string? State = null);

/// <summary>Read-only queries of the Zip Code Assignment screen (legacy ZipCodeComponent and EmployeeComponent.STR_TECHEMP_SQL).</summary>
public interface IZipCodeAssignmentQueries
{
    /// <summary>
    /// Active technicians ordered by last name (at most 1000; the legacy combos listed all of them): all of them, those whose emp_id starts with
    /// <paramref name="idPrefix"/> (digits), or those of <paramref name="employeeIds"/>.
    /// </summary>
    Task<IReadOnlyList<TechnicianOption>> GetTechniciansAsync(string? idPrefix, IReadOnlyCollection<int>? employeeIds, CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetAreaCodesAsync(string country, string state, CancellationToken ct = default);

    /// <summary>The counties (fips.county) of the zip codes of a US state.</summary>
    Task<IReadOnlyList<string>> GetCountiesAsync(string state, CancellationToken ct = default);

    /// <summary>The cities (USA) or municipalities (Canada) of a state or province.</summary>
    Task<IReadOnlyList<string>> GetCitiesAsync(string country, string state, CancellationToken ct = default);

    /// <summary>The emp_zip rows of the employee whose zip code is a zip code of the country.</summary>
    Task<PagedResult<AssignedZipCodeDto>> GetAssignedAsync(int employeeId, string country, string sort, bool descending, int page, int pageSize, CancellationToken ct = default);

    Task<PagedResult<ZipCodeCandidateDto>> GetCandidatesAsync(ZipCodeCriteria criteria, string sort, bool descending, int page, int pageSize, CancellationToken ct = default);

    Task<PagedResult<UnassignedZipCodeDto>> GetUnassignedAsync(UnassignedZipCriteria criteria, int page, int pageSize, CancellationToken ct = default);
}

/// <summary>
/// The writes of the screen over dbo.emp_zip. Each one is a set-based statement batch with parameters only; the caller runs
/// it in a transaction. Every written row gets last_update_userid and last_update_dt.
/// </summary>
public interface IZipCodeAssignmentStore
{
    /// <summary>
    /// The statements of usp_TechnicianArea_i_u_zipcode for the ticked rows: a row read with another employee moves to the
    /// technician (it must still exist), an unassigned zip code is added (no technician may have it now).
    /// </summary>
    Task<ZipWriteOutcome> AssignAsync(string country, int employeeId, IReadOnlyList<ZipCodeRow> rows, int userId, CancellationToken ct = default);

    /// <summary>The same for every zip code of the filter (legacy Select All).</summary>
    Task<ZipWriteOutcome> AssignMatchingAsync(ZipCodeCriteria criteria, int employeeId, int userId, CancellationToken ct = default);

    /// <summary>usp_TechnicianArea_u_ReAssignzipcode: every zip code of the employee moves to the new technician.</summary>
    Task<ZipWriteOutcome> ReassignAsync(int employeeId, int newEmployeeId, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>usp_TechnicianArea_u_Erasezipcode: the zip codes of the country (criteria null) or of the portion; returns the rows deleted.</summary>
    Task<int> EraseAsync(int employeeId, string country, ZipCodeCriteria? criteria, CancellationToken ct = default);

    /// <summary>The Unassigned Zip Code popup: each zip code is added to the technician of its row (no technician may have it now).</summary>
    Task<ZipWriteOutcome> AddUnassignedAsync(string country, IReadOnlyList<ZipCodeRow> rows, int userId, CancellationToken ct = default);
}
