using System.Globalization;
using System.Linq.Expressions;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Geography.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Acuative.InsideEdge.SharedKernel.Paging;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Geography.Queries;

/// <summary>
/// LINQ queries of the Zip Code Assignment screen over the legacy emp_zip, zipcode_us, zipcode_canada, fips, employee
/// and emp_emp_type tables (shared with the running WinForms application; no schema change). The reads are the legacy
/// ZipCodeComponent queries, filtered, sorted and paged on the server. The writes reproduce usp_TechnicianArea_i_u_zipcode,
/// usp_TechnicianArea_u_ReAssignzipcode and usp_TechnicianArea_u_Erasezipcode: the emp_zip rows of the zip codes involved
/// are read by key, the ticked rows are matched with them under the database comparison (case and trailing spaces
/// ignored), and the changes run as set-based deletes and updates plus one insert. The caller owns the transaction.
/// </summary>
public sealed class ZipCodeAssignmentQueries(AppDbContext context) : IZipCodeAssignmentQueries, IZipCodeAssignmentStore
{
    private const int MaxTechnicians = 1000;

    private const string Technician = "TECH";

    /// <summary>Zip codes per IN list: SQL Server accepts at most 2100 parameters in one command.</summary>
    private const int ChunkSize = 2000;

    // ---- Lists ----

    /// <summary>Legacy STR_TECHEMP_SQL: an active employee of type TECH with a last name.</summary>
    public async Task<IReadOnlyList<TechnicianOption>> GetTechniciansAsync(string? idPrefix, IReadOnlyCollection<int>? employeeIds, CancellationToken ct = default)
    {
        if (employeeIds is { Count: 0 })
        {
            return [];
        }

        var types = context.Set<EmployeeEmployeeType>();
        var query = context.Set<Employee>().Where(e =>
            e.ActiveInd == "Y" && e.LastName != "" && types.Any(t => t.EmployeeId == e.EmployeeId && t.EmployeeTypeCode == Technician));
        if (idPrefix is not null)
        {
            var pattern = idPrefix + "%";
            query = query.Where(e => EF.Functions.Like(e.EmployeeId.ToString(), pattern));
        }

        if (employeeIds is not null)
        {
            var ids = employeeIds.ToArray();
            query = query.Where(e => ids.Contains(e.EmployeeId));
        }

        var ordered = query.OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ThenBy(e => e.EmployeeId);
        return await (employeeIds is null ? ordered.Take(MaxTechnicians) : ordered)
            .Select(e => new TechnicianOption(e.EmployeeId, e.LastName.TrimEnd() + ", " + e.FirstName.TrimEnd(), e.State!.TrimEnd(), (int?)e.Zone))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> GetAreaCodesAsync(string country, string state, CancellationToken ct = default) =>
        IsUnitedStates(country)
            ? await context.Set<ZipCodeUs>()
                .Where(z => z.State == state && z.AreaCode != "")
                .Select(z => z.AreaCode.TrimEnd())
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync(ct)
            : await context.Set<ZipCodeCanada>()
                .Where(z => z.State == state && z.AreaCode != null && z.AreaCode != "")
                .Select(z => z.AreaCode!.TrimEnd())
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync(ct);

    public async Task<IReadOnlyList<string>> GetCountiesAsync(string state, CancellationToken ct = default) =>
        await (from zipCode in context.Set<ZipCodeUs>()
               join county in context.Set<Fips>() on zipCode.Fips equals county.Code
               where zipCode.State == state
               select county.County.TrimEnd())
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<string>> GetCitiesAsync(string country, string state, CancellationToken ct = default) =>
        IsUnitedStates(country)
            ? await context.Set<ZipCodeUs>().Where(z => z.State == state).Select(z => z.City.TrimEnd()).Distinct().OrderBy(c => c).ToListAsync(ct)
            : await context.Set<ZipCodeCanada>().Where(z => z.State == state).Select(z => z.City.TrimEnd()).Distinct().OrderBy(c => c).ToListAsync(ct);

    // ---- Grids ----

    public async Task<PagedResult<AssignedZipCodeDto>> GetAssignedAsync(
        int employeeId, string country, string sort, bool descending, int page, int pageSize, CancellationToken ct = default)
    {
        var us = IsUnitedStates(country);
        var employeeZips = context.Set<EmployeeZip>();
        var unitedStatesZips = context.Set<ZipCodeUs>();
        var canadaZips = context.Set<ZipCodeCanada>();
        var assigned = us
            ? employeeZips.Where(ez => ez.EmployeeId == employeeId && unitedStatesZips.Any(x => x.Zip == ez.Zip))
            : employeeZips.Where(ez => ez.EmployeeId == employeeId && canadaZips.Any(x => x.Zip == ez.Zip));

        // US: county and zone from fips, the area code of the zipcode_us row with the same state and fips first.
        // Canada: zone from the employee, city and area code of the zipcode_canada row in the same province first.
        var rows = us
            ? from ez in assigned
              join fips in context.Set<Fips>() on ez.Fips equals fips.Code into fipsJoin
              from f in fipsJoin.DefaultIfEmpty()
              from a in unitedStatesZips
                  .Where(zu => zu.Zip == ez.Zip)
                  .OrderBy(zu => zu.State == ez.State && zu.Fips == ez.Fips ? 0 : 1)
                  .ThenBy(zu => zu.AreaCode)
                  .Take(1)
                  .DefaultIfEmpty()
              select new AssignedRow
              {
                  Zip = ez.Zip,
                  State = ez.State,
                  Fips = ez.Fips,
                  County = f!.County,
                  City = null,
                  AreaCode = a!.AreaCode,
                  Zone = (short?)f!.Zone,
                  LastUpdateUserId = ez.LastUpdateUserId,
                  LastUpdateDateTime = ez.LastUpdateDateTime,
                  RowVersion = ez.RowVersion,
              }
            : from ez in assigned
              join employee in context.Set<Employee>() on ez.EmployeeId equals employee.EmployeeId into employeeJoin
              from e in employeeJoin.DefaultIfEmpty()
              from a in canadaZips
                  .Where(zc => zc.Zip == ez.Zip)
                  .OrderBy(zc => zc.State == ez.State ? 0 : 1)
                  .ThenBy(zc => zc.City)
                  .Take(1)
                  .DefaultIfEmpty()
              select new AssignedRow
              {
                  Zip = ez.Zip,
                  State = ez.State,
                  Fips = null,
                  County = null,
                  City = a!.City,
                  AreaCode = a!.AreaCode,
                  Zone = e!.Zone,
                  LastUpdateUserId = ez.LastUpdateUserId,
                  LastUpdateDateTime = ez.LastUpdateDateTime,
                  RowVersion = ez.RowVersion,
              };

        Expression<Func<AssignedRow, object?>> primary = sort switch
        {
            ZipCodeSort.Zone => r => r.Zone,
            ZipCodeSort.Fips when us => r => r.Fips,
            ZipCodeSort.County when us => r => r.County,
            ZipCodeSort.City when !us => r => r.City,
            ZipCodeSort.State => r => r.State,
            ZipCodeSort.AreaCode => r => r.AreaCode,
            _ => r => r.Zip
        };
        var primaryName = sort switch
        {
            ZipCodeSort.Zone or ZipCodeSort.State or ZipCodeSort.AreaCode => sort,
            ZipCodeSort.Fips or ZipCodeSort.County when us => sort,
            ZipCodeSort.City when !us => sort,
            _ => ZipCodeSort.Zip
        };
        var ordered = descending ? rows.OrderByDescending(primary) : rows.OrderBy(primary);
        if (primaryName != ZipCodeSort.Zip)
        {
            ordered = ordered.ThenBy(r => r.Zip);
        }

        var total = await assigned.CountAsync(ct);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new AssignedZipCodeDto(
                r.Zip.TrimEnd(),
                r.State.TrimEnd(),
                r.Fips!.TrimEnd(),
                r.County!.TrimEnd(),
                r.City!.TrimEnd(),
                r.AreaCode!.TrimEnd(),
                (int?)r.Zone,
                r.LastUpdateUserId,
                r.LastUpdateDateTime,
                r.RowVersion))
            .ToListAsync(ct);
        return new PagedResult<AssignedZipCodeDto>(items, page, pageSize, total);
    }

    public async Task<PagedResult<ZipCodeCandidateDto>> GetCandidatesAsync(
        ZipCodeCriteria criteria, string sort, bool descending, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var us = criteria.IsUnitedStates;
        var candidates = Candidates(criteria);
        var rows = from c in candidates
                   join employee in context.Set<Employee>() on c.EmployeeId equals (int?)employee.EmployeeId into employeeJoin
                   from e in employeeJoin.DefaultIfEmpty()
                   select new CandidateView
                   {
                       Zip = c.Zip,
                       State = c.State,
                       Fips = c.Fips,
                       County = c.County,
                       City = c.City,
                       AreaCode = c.AreaCode,
                       EmployeeId = c.EmployeeId,
                       EmployeeZone = e!.Zone,
                       EmployeeLastName = e!.LastName,
                       EmployeeFirstName = e!.FirstName,
                   };

        var columns = new Dictionary<string, Expression<Func<CandidateView, object?>>>
        {
            [ZipCodeSort.Zip] = r => r.Zip,
            [ZipCodeSort.Zone] = r => r.EmployeeZone,
            [ZipCodeSort.Fips] = r => r.Fips,
            [ZipCodeSort.County] = r => r.County,
            [ZipCodeSort.City] = r => r.City,
            [ZipCodeSort.State] = r => r.State,
            [ZipCodeSort.AreaCode] = r => r.AreaCode,
            [ZipCodeSort.EmployeeId] = r => r.EmployeeId,
            [ZipCodeSort.EmployeeName] = r => r.EmployeeLastName,
        };
        var primary = sort switch
        {
            ZipCodeSort.Zone or ZipCodeSort.State or ZipCodeSort.AreaCode or ZipCodeSort.EmployeeId or ZipCodeSort.EmployeeName => sort,
            ZipCodeSort.Fips or ZipCodeSort.County when us => sort,
            ZipCodeSort.City when !us => sort,
            _ => ZipCodeSort.Zip
        };
        string[] tiebreakers = us
            ? [ZipCodeSort.Zip, ZipCodeSort.State, ZipCodeSort.Fips, ZipCodeSort.County, ZipCodeSort.AreaCode, ZipCodeSort.EmployeeId]
            : [ZipCodeSort.Zip, ZipCodeSort.State, ZipCodeSort.City, ZipCodeSort.AreaCode, ZipCodeSort.EmployeeId];
        var ordered = descending ? rows.OrderByDescending(columns[primary]) : rows.OrderBy(columns[primary]);
        foreach (var tiebreaker in tiebreakers.Where(t => t != primary))
        {
            ordered = ordered.ThenBy(columns[tiebreaker]);
        }

        var total = await candidates.CountAsync(ct);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ZipCodeCandidateDto(
                r.Zip.TrimEnd(),
                r.State.TrimEnd(),
                r.Fips!.TrimEnd(),
                r.County!.TrimEnd(),
                r.City!.TrimEnd(),
                r.AreaCode!.TrimEnd(),
                (int?)r.EmployeeZone,
                r.EmployeeId,
                r.EmployeeId == null ? null : r.EmployeeLastName!.TrimEnd() + "," + r.EmployeeFirstName!.TrimEnd()))
            .ToListAsync(ct);
        return new PagedResult<ZipCodeCandidateDto>(items, page, pageSize, total);
    }

    public async Task<PagedResult<UnassignedZipCodeDto>> GetUnassignedAsync(UnassignedZipCriteria criteria, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        // Legacy v_UnAssignedUS and v_UnAssignedCA: the zip codes no technician has, one row per displayed column set.
        var us = IsUnitedStates(criteria.Country);
        var employeeZips = context.Set<EmployeeZip>();
        var types = context.Set<EmployeeEmployeeType>();
        var source = us
            ? from zu in context.Set<ZipCodeUs>()
              join f in context.Set<Fips>() on zu.Fips equals f.Code
              where !employeeZips.Any(tz => tz.Zip == zu.Zip && types.Any(tt => tt.EmployeeId == tz.EmployeeId && tt.EmployeeTypeCode == Technician))
              select new UnassignedSource { Zip = zu.Zip, State = zu.State, Fips = zu.Fips, Zone = (int?)f.Zone, AreaCode = zu.AreaCode, City = zu.City }
            : from zc in context.Set<ZipCodeCanada>()
              where !employeeZips.Any(tz => tz.Zip == zc.Zip && types.Any(tt => tt.EmployeeId == tz.EmployeeId && tt.EmployeeTypeCode == Technician))
              select new UnassignedSource { Zip = zc.Zip, State = zc.State, Fips = null, Zone = null, AreaCode = zc.AreaCode, City = zc.City };
        if (criteria is { Column: { } column, Operator: { } comparison, Value: { } value })
        {
            source = source.Where(UnassignedFilter(us, column, comparison, value));
        }

        var distinct = source
            .Select(s => new UnassignedRow { Zip = s.Zip, State = s.State, Fips = s.Fips, Zone = s.Zone, AreaCode = s.AreaCode })
            .Distinct();
        var ordered = us
            ? distinct.OrderBy(u => u.Zip).ThenBy(u => u.State).ThenBy(u => u.Fips).ThenBy(u => u.AreaCode)
            : distinct.OrderBy(u => u.Zip).ThenBy(u => u.State).ThenBy(u => u.AreaCode);
        var total = await distinct.CountAsync(ct);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UnassignedZipCodeDto(u.Zip.TrimEnd(), u.State.TrimEnd(), u.Fips!.TrimEnd(), u.Zone, u.AreaCode!.TrimEnd()))
            .ToListAsync(ct);
        return new PagedResult<UnassignedZipCodeDto>(items, page, pageSize, total);
    }

    // ---- Writes ----

    public Task<ZipWriteOutcome> AssignAsync(string country, int employeeId, IReadOnlyList<ZipCodeRow> rows, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(rows);

        return Translate(async () =>
        {
            var distinct = DistinctRows(rows);
            var zips = DistinctZips(distinct);
            if (await FirstUnknownAsync(country, distinct, zips, ct) is { } unknown)
            {
                return new ZipWriteOutcome(ZipWriteStatus.UnknownZipCode, 0, 0, unknown.Zip, unknown.State);
            }

            // The procedure's concurrency check: a row read with an employee must still be there, and a zip code read as
            // unassigned must still have no technician.
            var holders = await HoldersAsync(zips, ct);
            var byZip = holders.ToLookup(h => Key(h.Zip));
            if (distinct.Any(r => r.EmployeeId is { } id
                    ? !byZip[Key(r.Zip)].Any(h => h.EmployeeId == id)
                    : byZip[Key(r.Zip)].Any(h => h.IsTechnician)))
            {
                return new ZipWriteOutcome(ZipWriteStatus.Changed, 0, 0);
            }

            return await MoveAndAddAsync(distinct, holders, employeeId, userId, ct);
        });
    }

    public Task<ZipWriteOutcome> AssignMatchingAsync(ZipCodeCriteria criteria, int employeeId, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        return Translate(async () =>
        {
            var candidates = Candidates(criteria);
            var rows = (await candidates
                    .Select(c => new { c.Zip, c.State, c.Fips, c.EmployeeId })
                    .Distinct()
                    .ToListAsync(ct))
                .Select(c => new ZipCodeRow(c.Zip, c.State, c.Fips, c.EmployeeId))
                .ToList();
            var own = await context.Set<EmployeeZip>()
                .Where(ez => ez.EmployeeId == employeeId && candidates.Any(c => c.Zip == ez.Zip))
                .Select(ez => ez.Zip)
                .ToListAsync(ct);

            // Each candidate row with an employee is that employee's emp_zip row (the candidates join emp_zip on its key).
            var holders = rows
                .Where(r => r.EmployeeId is not null)
                .Select(r => new Holder(r.Zip, r.EmployeeId!.Value, false))
                .Concat(own.Select(zip => new Holder(zip, employeeId, false)))
                .DistinctBy(h => (Key(h.Zip), h.EmployeeId))
                .ToList();
            return await MoveAndAddAsync(rows, holders, employeeId, userId, ct);
        });
    }

    public Task<ZipWriteOutcome> ReassignAsync(int employeeId, int newEmployeeId, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(rowVersion);

        return Translate(async () =>
        {
            var employeeZips = context.Set<EmployeeZip>();
            if (!await employeeZips.AnyAsync(ez => ez.EmployeeId == employeeId, ct))
            {
                return new ZipWriteOutcome(ZipWriteStatus.NothingAssigned, 0, 0);
            }

            if (!await employeeZips.AnyAsync(ez => ez.EmployeeId == employeeId && ez.RowVersion == rowVersion, ct))
            {
                return new ZipWriteOutcome(ZipWriteStatus.Changed, 0, 0);
            }

            // A zip code the new technician already has stays with the new technician; the other rows move.
            var moved = await employeeZips
                .Where(ez => ez.EmployeeId == employeeId && employeeZips.Any(own => own.Zip == ez.Zip && own.EmployeeId == newEmployeeId))
                .ExecuteDeleteAsync(ct);
            moved += await employeeZips
                .Where(ez => ez.EmployeeId == employeeId)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(ez => ez.EmployeeId, newEmployeeId)
                        .SetProperty(ez => ez.LastUpdateUserId, userId)
                        .SetProperty(ez => ez.LastUpdateDateTime, ez => DateTime.Now),
                    ct);
            return new ZipWriteOutcome(ZipWriteStatus.Done, 0, moved);
        });
    }

    public Task<int> EraseAsync(int employeeId, string country, ZipCodeCriteria? criteria, CancellationToken ct = default)
    {
        var us = IsUnitedStates(country);
        var unitedStatesZips = context.Set<ZipCodeUs>();
        var canadaZips = context.Set<ZipCodeCanada>();
        var rows = context.Set<EmployeeZip>().Where(ez => ez.EmployeeId == employeeId);
        var states = criteria?.States.ToArray() ?? [];
        var areaCodes = criteria?.AreaCodes.ToArray() ?? [];
        var counties = criteria?.Counties.ToArray() ?? [];
        var cities = criteria?.Cities.ToArray() ?? [];
        var zipFrom = criteria?.ZipFrom;
        var zipThru = criteria?.ZipThru;
        var query = criteria?.Option switch
        {
            null => us
                ? rows.Where(ez => unitedStatesZips.Any(x => x.Zip == ez.Zip))
                : rows.Where(ez => canadaZips.Any(x => x.Zip == ez.Zip)),
            ZipAssignmentOption.State => rows.Where(ez => states.Contains(ez.State)),
            ZipAssignmentOption.AreaCode => us
                ? rows.Where(ez => states.Contains(ez.State)
                    && unitedStatesZips.Any(x => x.Zip == ez.Zip && states.Contains(x.State) && areaCodes.Contains(x.AreaCode)))
                : rows.Where(ez => states.Contains(ez.State)
                    && canadaZips.Any(x => x.Zip == ez.Zip && states.Contains(x.State) && areaCodes.Contains(x.AreaCode!))),
            ZipAssignmentOption.County => rows.Where(ez => states.Contains(ez.State)
                && context.Set<Fips>().Any(f => f.Code == ez.Fips && counties.Contains(f.County))),
            ZipAssignmentOption.City => us
                ? rows.Where(ez => states.Contains(ez.State)
                    && unitedStatesZips.Any(x => x.Zip == ez.Zip && states.Contains(x.State) && cities.Contains(x.City)))
                : rows.Where(ez => states.Contains(ez.State)
                    && canadaZips.Any(x => x.Zip == ez.Zip && states.Contains(x.State) && cities.Contains(x.City))),
            ZipAssignmentOption.ZipCodeBlock => us
                ? rows.Where(ez => string.Compare(ez.Zip, zipFrom) >= 0 && string.Compare(ez.Zip, zipThru) <= 0
                    && unitedStatesZips.Any(x => x.Zip == ez.Zip))
                : rows.Where(ez => string.Compare(ez.Zip, zipFrom) >= 0 && string.Compare(ez.Zip, zipThru) <= 0
                    && canadaZips.Any(x => x.Zip == ez.Zip)),
            _ => throw new ArgumentException("Unknown assignment option.", nameof(criteria))
        };

        return Translate(() => query.ExecuteDeleteAsync(ct));
    }

    public Task<ZipWriteOutcome> AddUnassignedAsync(string country, IReadOnlyList<ZipCodeRow> rows, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(rows);

        return Translate(async () =>
        {
            var distinct = DistinctRows(rows);
            var zips = DistinctZips(distinct);
            if (await FirstUnknownAsync(country, distinct, zips, ct) is { } unknown)
            {
                return new ZipWriteOutcome(ZipWriteStatus.UnknownZipCode, 0, 0, unknown.Zip, unknown.State);
            }

            var holders = await HoldersAsync(zips, ct);
            var byZip = holders.ToLookup(h => Key(h.Zip));
            if (distinct.Any(r => byZip[Key(r.Zip)].Any(h => h.IsTechnician)))
            {
                return new ZipWriteOutcome(ZipWriteStatus.Changed, 0, 0);
            }

            // One row per zip code and employee (the first by state, then fips) that the employee does not have yet.
            var added = distinct
                .Where(r => r.EmployeeId is not null)
                .GroupBy(r => (Zip: Key(r.Zip), EmployeeId: r.EmployeeId!.Value))
                .Where(g => !byZip[g.Key.Zip].Any(h => h.EmployeeId == g.Key.EmployeeId))
                .Select(g => FirstByStateAndFips(g))
                .ToList();
            if (added.Count > 0)
            {
                var now = await DatabaseNowAsync(ct);
                await InsertAsync(added.Select(r => NewRow(r, r.EmployeeId!.Value, userId, now)).ToList(), ct);
            }

            return new ZipWriteOutcome(ZipWriteStatus.Done, added.Count, 0);
        });
    }

    // ---- Helpers ----

    /// <summary>
    /// The zip codes of the filter (legacy RETRIEVE_* queries): one row per zip code row and employee that has it (the
    /// emp_zip row of the same zip code and state).
    /// </summary>
    private IQueryable<CandidateRow> Candidates(ZipCodeCriteria criteria)
    {
        var states = criteria.States.ToArray();
        var areaCodes = criteria.AreaCodes.ToArray();
        var counties = criteria.Counties.ToArray();
        var cities = criteria.Cities.ToArray();
        var zipFrom = criteria.ZipFrom;
        var zipThru = criteria.ZipThru;

        IQueryable<ZipSource> source = criteria.IsUnitedStates
            ? from zu in context.Set<ZipCodeUs>()
              join f in context.Set<Fips>() on zu.Fips equals f.Code
              select new ZipSource { Zip = zu.Zip, State = zu.State, Fips = zu.Fips, County = f.County, City = zu.City, AreaCode = zu.AreaCode }
            : from zc in context.Set<ZipCodeCanada>()
              select new ZipSource { Zip = zc.Zip, State = zc.State, Fips = null, County = null, City = zc.City, AreaCode = zc.AreaCode };
        source = (criteria.IsUnitedStates, criteria.Option) switch
        {
            (_, ZipAssignmentOption.State) => source.Where(z => states.Contains(z.State)),
            (_, ZipAssignmentOption.AreaCode) => source.Where(z => states.Contains(z.State) && areaCodes.Contains(z.AreaCode!)),
            (true, ZipAssignmentOption.County) => source.Where(z => states.Contains(z.State) && counties.Contains(z.County!)),
            (_, ZipAssignmentOption.City) => source.Where(z => states.Contains(z.State) && cities.Contains(z.City!)),
            (_, ZipAssignmentOption.ZipCodeBlock) => source.Where(z => string.Compare(z.Zip, zipFrom) >= 0 && string.Compare(z.Zip, zipThru) <= 0),
            _ => throw new ArgumentException("Unknown assignment option.", nameof(criteria))
        };

        var zipCodes = criteria.IsUnitedStates
            ? source.Select(z => new ZipSource { Zip = z.Zip, State = z.State, Fips = z.Fips, County = z.County, City = null, AreaCode = z.AreaCode }).Distinct()
            : source.Select(z => new ZipSource { Zip = z.Zip, State = z.State, Fips = null, County = null, City = z.City, AreaCode = z.AreaCode }).Distinct();
        return from z in zipCodes
               join employeeZip in context.Set<EmployeeZip>() on new { z.Zip, z.State } equals new { employeeZip.Zip, employeeZip.State } into employeeZipJoin
               from ez in employeeZipJoin.DefaultIfEmpty()
               select new CandidateRow
               {
                   Zip = z.Zip,
                   State = z.State,
                   Fips = z.Fips,
                   County = z.County,
                   City = z.City,
                   AreaCode = z.AreaCode,
                   EmployeeId = (int?)ez!.EmployeeId,
               };
    }

    /// <summary>
    /// usp_TechnicianArea_i_u_zipcode for the rows: the zip codes of other employees move to the technician (one row per
    /// zip code, the lowest employee id, is updated; a zip code the technician already has, or a second row of the same zip
    /// code, is removed instead of breaking the emp_zip key), then every zip code the technician does not have yet is added
    /// (the first row by state, then fips). Moved counts the updated and removed rows.
    /// </summary>
    private async Task<ZipWriteOutcome> MoveAndAddAsync(
        IReadOnlyList<ZipCodeRow> rows, IReadOnlyList<Holder> holders, int employeeId, int userId, CancellationToken ct)
    {
        var own = holders.Where(h => h.EmployeeId == employeeId).Select(h => Key(h.Zip)).ToHashSet(StringComparer.Ordinal);
        var wanted = rows.Where(r => r.EmployeeId is not null).Select(r => (Key(r.Zip), r.EmployeeId!.Value)).ToHashSet();
        var moving = holders.Where(h => h.EmployeeId != employeeId && wanted.Contains((Key(h.Zip), h.EmployeeId))).ToList();
        var kept = moving
            .GroupBy(h => Key(h.Zip), StringComparer.Ordinal)
            .Where(g => !own.Contains(g.Key))
            .Select(g => g.MinBy(h => h.EmployeeId)!)
            .ToList();
        var removed = moving.Except(kept).ToList();
        own.UnionWith(kept.Select(h => Key(h.Zip)));
        var added = rows
            .GroupBy(r => Key(r.Zip), StringComparer.Ordinal)
            .Where(g => !own.Contains(g.Key))
            .Select(g => FirstByStateAndFips(g))
            .ToList();
        if (moving.Count == 0 && added.Count == 0)
        {
            return new ZipWriteOutcome(ZipWriteStatus.Done, 0, 0);
        }

        var now = await DatabaseNowAsync(ct);
        var employeeZips = context.Set<EmployeeZip>();
        foreach (var (holder, zips) in ByEmployee(removed))
        {
            await employeeZips.Where(ez => ez.EmployeeId == holder && zips.Contains(ez.Zip)).ExecuteDeleteAsync(ct);
        }

        foreach (var (holder, zips) in ByEmployee(kept))
        {
            await employeeZips
                .Where(ez => ez.EmployeeId == holder && zips.Contains(ez.Zip))
                .ExecuteUpdateAsync(
                    s => s.SetProperty(ez => ez.EmployeeId, employeeId)
                        .SetProperty(ez => ez.LastUpdateUserId, userId)
                        .SetProperty(ez => ez.LastUpdateDateTime, now),
                    ct);
        }

        await InsertAsync(added.Select(r => NewRow(r, employeeId, userId, now)).ToList(), ct);
        return new ZipWriteOutcome(ZipWriteStatus.Done, added.Count, moving.Count);
    }

    /// <summary>The first row of the unknown zip codes by zip (US: zip, state and fips of a zipcode_us row; Canada: zip and province of a zipcode_canada row, no fips).</summary>
    private async Task<ZipCodeRow?> FirstUnknownAsync(string country, IReadOnlyList<ZipCodeRow> rows, IReadOnlyList<string> zips, CancellationToken ct)
    {
        IEnumerable<ZipCodeRow> unknown;
        if (IsUnitedStates(country))
        {
            var known = new HashSet<(string?, string?, string?)>();
            foreach (var chunk in zips.Chunk(ChunkSize))
            {
                known.UnionWith((await context.Set<ZipCodeUs>()
                        .Where(zu => chunk.Contains(zu.Zip))
                        .Select(zu => new { zu.Zip, zu.State, zu.Fips })
                        .ToListAsync(ct))
                    .Select(k => (Key(k.Zip), Key(k.State), Key(k.Fips))));
            }

            unknown = rows.Where(r => r.Fips is null || !known.Contains((Key(r.Zip), Key(r.State), Key(r.Fips))));
        }
        else
        {
            var known = new HashSet<(string?, string?)>();
            foreach (var chunk in zips.Chunk(ChunkSize))
            {
                known.UnionWith((await context.Set<ZipCodeCanada>()
                        .Where(zc => chunk.Contains(zc.Zip))
                        .Select(zc => new { zc.Zip, zc.State })
                        .ToListAsync(ct))
                    .Select(k => (Key(k.Zip), Key(k.State))));
            }

            unknown = rows.Where(r => r.Fips is not null || !known.Contains((Key(r.Zip), Key(r.State))));
        }

        return unknown.OrderBy(r => Key(r.Zip), StringComparer.Ordinal).ThenBy(r => r.EmployeeId).FirstOrDefault();
    }

    /// <summary>Every emp_zip row of the zip codes, and whether its employee is a technician (of type TECH, active or not).</summary>
    private async Task<IReadOnlyList<Holder>> HoldersAsync(IReadOnlyList<string> zips, CancellationToken ct)
    {
        var types = context.Set<EmployeeEmployeeType>();
        var holders = new List<Holder>();
        foreach (var chunk in zips.Chunk(ChunkSize))
        {
            holders.AddRange(await context.Set<EmployeeZip>()
                .Where(ez => chunk.Contains(ez.Zip))
                .Select(ez => new Holder(ez.Zip, ez.EmployeeId, types.Any(t => t.EmployeeId == ez.EmployeeId && t.EmployeeTypeCode == Technician)))
                .ToListAsync(ct));
        }

        return holders;
    }

    /// <summary>The time of the database server (GETDATE()), read once so that every row of one write gets the same value.</summary>
    private Task<DateTime> DatabaseNowAsync(CancellationToken ct) =>
        context.Set<Fips>().Select(_ => DateTime.Now).FirstAsync(ct);

    private async Task InsertAsync(IReadOnlyList<EmployeeZip> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
        {
            return;
        }

        context.Set<EmployeeZip>().AddRange(rows);
        try
        {
            await context.SaveChangesAsync(ct);
        }
        finally
        {
            foreach (var row in rows)
            {
                context.Entry(row).State = EntityState.Detached;
            }
        }
    }

    private static EmployeeZip NewRow(ZipCodeRow row, int employeeId, int userId, DateTime now) => new()
    {
        Zip = row.Zip,
        State = row.State,
        EmployeeId = employeeId,
        Fips = row.Fips,
        LastUpdateUserId = userId,
        LastUpdateDateTime = now,
    };

    /// <summary>The rows without duplicates under the database comparison (the legacy SELECT DISTINCT).</summary>
    private static List<ZipCodeRow> DistinctRows(IEnumerable<ZipCodeRow> rows) =>
        rows.DistinctBy(r => (Key(r.Zip), Key(r.State), Key(r.Fips), r.EmployeeId)).ToList();

    private static List<string> DistinctZips(IEnumerable<ZipCodeRow> rows) =>
        rows.Select(r => r.Zip).DistinctBy(Key, StringComparer.Ordinal).ToList();

    /// <summary>The row the legacy ROW_NUMBER() OVER (... ORDER BY state, fips) = 1 picks (a NULL fips first).</summary>
    private static ZipCodeRow FirstByStateAndFips(IEnumerable<ZipCodeRow> rows) =>
        rows.OrderBy(r => Key(r.State), StringComparer.Ordinal)
            .ThenBy(r => r.Fips is not null)
            .ThenBy(r => Key(r.Fips), StringComparer.Ordinal)
            .First();

    private static IEnumerable<(int EmployeeId, string[] Zips)> ByEmployee(IEnumerable<Holder> holders) =>
        holders.GroupBy(h => h.EmployeeId).SelectMany(g => g.Select(h => h.Zip).Chunk(ChunkSize).Select(zips => (g.Key, zips)));

    /// <summary>A value as the database compares it: case-insensitive collation, trailing spaces ignored.</summary>
    private static string? Key(string? value) => value?.TrimEnd(' ').ToUpperInvariant();

    /// <summary>"column operator value" of the Unassigned filter; Zone compares as a number.</summary>
    private static Expression<Func<UnassignedSource, bool>> UnassignedFilter(bool us, string column, string comparison, string value)
    {
        var property = (us, column) switch
        {
            (true, UnassignedZipColumn.Zip) or (false, UnassignedZipColumn.Zip) => nameof(UnassignedSource.Zip),
            (true, UnassignedZipColumn.Zone) => nameof(UnassignedSource.Zone),
            (true, UnassignedZipColumn.Fips) => nameof(UnassignedSource.Fips),
            (true, UnassignedZipColumn.State) or (false, UnassignedZipColumn.State) => nameof(UnassignedSource.State),
            (true, UnassignedZipColumn.AreaCode) or (false, UnassignedZipColumn.AreaCode) => nameof(UnassignedSource.AreaCode),
            (false, UnassignedZipColumn.City) => nameof(UnassignedSource.City),
            _ => throw new ArgumentException("Unknown column.", nameof(column))
        };
        var operation = comparison switch
        {
            UnassignedZipOperator.Equal => ExpressionType.Equal,
            UnassignedZipOperator.GreaterThan => ExpressionType.GreaterThan,
            UnassignedZipOperator.LessThan => ExpressionType.LessThan,
            UnassignedZipOperator.GreaterOrEqual => ExpressionType.GreaterThanOrEqual,
            UnassignedZipOperator.LessOrEqual => ExpressionType.LessThanOrEqual,
            UnassignedZipOperator.NotEqual => ExpressionType.NotEqual,
            _ => throw new ArgumentException("Unknown operator.", nameof(comparison))
        };

        var row = Expression.Parameter(typeof(UnassignedSource), "u");
        Expression left = Expression.Property(row, property);
        Expression body;
        if (column == UnassignedZipColumn.Zone)
        {
            var number = int.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);
            // EF sends the value as a smallint parameter (the type of fips.zone, never NULL). A number above the smallint
            // range would overflow it, so its outcome is fixed here: every zone is below it, as the int comparison found.
            body = number > short.MaxValue
                ? Expression.Constant(operation is ExpressionType.NotEqual or ExpressionType.LessThan or ExpressionType.LessThanOrEqual)
                : Expression.MakeBinary(operation, left, Expression.Convert(Captured(number), typeof(int?)));
        }
        else
        {
            // string.Compare(column, value) op 0 translates to "column op @value"; a NULL column never matches, as in SQL.
            var compare = Expression.Call(
                typeof(string).GetMethod(nameof(string.Compare), [typeof(string), typeof(string)])!,
                left,
                Captured(value));
            body = Expression.AndAlso(
                Expression.NotEqual(left, Expression.Constant(null, typeof(string))),
                Expression.MakeBinary(operation, compare, Expression.Constant(0)));
        }

        return Expression.Lambda<Func<UnassignedSource, bool>>(body, row);
    }

    /// <summary>A value as a captured variable, so that EF sends it as a parameter.</summary>
    private static Expression Captured<T>(T value)
    {
        Expression<Func<T>> capture = () => value;
        return capture.Body;
    }

    private static bool IsUnitedStates(string country) => country == "US";

    /// <summary>SQL errors as the application's exceptions (duplicate key, foreign key, legacy concurrency error 50010).</summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception ex) when (SqlErrorOf(ex) is { } sql && Is(sql, 2601, 2627))
        {
            throw new DuplicateKeyException("A zip code is already assigned to the technician.", sql);
        }
        catch (Exception ex) when (SqlErrorOf(ex) is { } sql && Is(sql, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", sql);
        }
        catch (Exception ex) when (SqlErrorOf(ex) is { } sql && sql.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The zip codes were changed since they were read.", sql);
        }
    }

    /// <summary>The SqlException of a failed command: thrown as is by a query or ExecuteUpdate/ExecuteDelete, inside a DbUpdateException by SaveChanges.</summary>
    private static SqlException? SqlErrorOf(Exception exception) =>
        exception as SqlException ?? (exception as DbUpdateException)?.InnerException as SqlException;

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));

    private sealed record Holder(string Zip, int EmployeeId, bool IsTechnician);

    private sealed class AssignedRow
    {
        public string Zip { get; init; } = null!;
        public string State { get; init; } = null!;
        public string? Fips { get; init; }
        public string? County { get; init; }
        public string? City { get; init; }
        public string? AreaCode { get; init; }
        public short? Zone { get; init; }
        public int LastUpdateUserId { get; init; }
        public DateTime LastUpdateDateTime { get; init; }
        public byte[] RowVersion { get; init; } = null!;
    }

    private sealed class ZipSource
    {
        public string Zip { get; init; } = null!;
        public string State { get; init; } = null!;
        public string? Fips { get; init; }
        public string? County { get; init; }
        public string? City { get; init; }
        public string? AreaCode { get; init; }
    }

    private sealed class CandidateRow
    {
        public string Zip { get; init; } = null!;
        public string State { get; init; } = null!;
        public string? Fips { get; init; }
        public string? County { get; init; }
        public string? City { get; init; }
        public string? AreaCode { get; init; }
        public int? EmployeeId { get; init; }
    }

    private sealed class CandidateView
    {
        public string Zip { get; init; } = null!;
        public string State { get; init; } = null!;
        public string? Fips { get; init; }
        public string? County { get; init; }
        public string? City { get; init; }
        public string? AreaCode { get; init; }
        public int? EmployeeId { get; init; }
        public short? EmployeeZone { get; init; }
        public string? EmployeeLastName { get; init; }
        public string? EmployeeFirstName { get; init; }
    }

    private sealed class UnassignedSource
    {
        public string Zip { get; init; } = null!;
        public string State { get; init; } = null!;
        public string? Fips { get; init; }
        public int? Zone { get; init; }
        public string? AreaCode { get; init; }
        public string? City { get; init; }
    }

    private sealed class UnassignedRow
    {
        public string Zip { get; init; } = null!;
        public string State { get; init; } = null!;
        public string? Fips { get; init; }
        public int? Zone { get; init; }
        public string? AreaCode { get; init; }
    }
}
