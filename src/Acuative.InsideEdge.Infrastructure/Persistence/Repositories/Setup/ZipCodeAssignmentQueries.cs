using System.Data;
using System.Globalization;
using System.Xml.Linq;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL of the Zip Code Assignment screen over the legacy emp_zip, zipcode_us, zipcode_canada, fips,
/// employee and emp_emp_type tables (shared with the running WinForms application; no schema change). The reads are the
/// legacy ZipCodeComponent queries, filtered and paged on the server. The writes reproduce usp_TechnicianArea_i_u_zipcode,
/// usp_TechnicianArea_u_ReAssignzipcode and usp_TechnicianArea_u_Erasezipcode as set-based batches: lists travel as
/// parameters (an xml parameter for row lists), never inside the SQL text.
/// </summary>
public sealed class ZipCodeAssignmentQueries(IDapperContext dapper) : IZipCodeAssignmentQueries, IZipCodeAssignmentStore
{
    private const int MaxTechnicians = 1000;

    /// <summary>Legacy STR_TECHEMP_SQL: an active employee of type TECH with a last name.</summary>
    private const string ActiveTechnician =
        "e.[active_ind] = 'Y' AND e.[emp_last_name] <> '' " +
        "AND EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id] AND t.[emp_type_cd] = 'TECH')";

    /// <summary>A technician (an employee of type TECH, active or not) has the zip code: the "zip &lt;&gt; ALL" sub-query of v_UnAssignedUS.</summary>
    private const string TechnicianHasZip =
        "EXISTS (SELECT 1 FROM [dbo].[emp_zip] tz INNER JOIN [dbo].[emp_emp_type] tt ON tt.[emp_id] = tz.[emp_id] AND tt.[emp_type_cd] = 'TECH' WHERE tz.[zip] = {0})";

    /// <summary>The variables and the work table of the write batches.</summary>
    private const string Variables =
        "DECLARE @now datetime = GETDATE(), @status int = 0, @added int = 0, @moved int = 0, @zip varchar(9) = NULL, @state varchar(3) = NULL; " +
        "DECLARE @r TABLE ([zip] varchar(9) NOT NULL, [state] varchar(3) NOT NULL, [fips] varchar(5) NULL, [emp_id] int NULL, INDEX [ix_r] CLUSTERED ([zip], [emp_id])); " +
        "DECLARE @m TABLE ([zip] varchar(9) NOT NULL, [emp_id] int NOT NULL, [keep] bit NOT NULL, PRIMARY KEY ([zip], [emp_id])); ";

    /// <summary>Fills @r from the @rows xml parameter: one r element per row with z (zip), s (state), f (fips) and e (employee).</summary>
    private const string RowsFromXml =
        "INSERT INTO @r ([zip], [state], [fips], [emp_id]) " +
        "SELECT DISTINCT n.x.value('@z', 'varchar(9)'), n.x.value('@s', 'varchar(3)'), n.x.value('@f', 'varchar(5)'), n.x.value('@e', 'int') " +
        "FROM @rows.nodes('/rows/r') AS n(x); ";

    /// <summary>
    /// usp_TechnicianArea_i_u_zipcode for the rows of @r: the zip codes of other employees move to @employeeId (one row per
    /// zip code is updated; a zip code the technician already has, or a second row of the same zip code, is removed instead
    /// of breaking the emp_zip key), then every zip code of @r the technician does not have yet is added.
    /// </summary>
    private const string MoveAndAdd =
        "INSERT INTO @m ([zip], [emp_id], [keep]) " +
        "SELECT ez.[zip], ez.[emp_id], CASE WHEN ROW_NUMBER() OVER (PARTITION BY ez.[zip] ORDER BY ez.[emp_id]) = 1 " +
        "AND NOT EXISTS (SELECT 1 FROM [dbo].[emp_zip] own WHERE own.[zip] = ez.[zip] AND own.[emp_id] = @employeeId) THEN 1 ELSE 0 END " +
        "FROM [dbo].[emp_zip] ez WHERE ez.[emp_id] <> @employeeId AND EXISTS (SELECT 1 FROM @r r WHERE r.[zip] = ez.[zip] AND r.[emp_id] = ez.[emp_id]); " +
        "DELETE ez FROM [dbo].[emp_zip] ez INNER JOIN @m m ON m.[zip] = ez.[zip] AND m.[emp_id] = ez.[emp_id] WHERE m.[keep] = 0; " +
        "UPDATE ez SET [emp_id] = @employeeId, [last_update_userid] = @userId, [last_update_dt] = @now " +
        "FROM [dbo].[emp_zip] ez INNER JOIN @m m ON m.[zip] = ez.[zip] AND m.[emp_id] = ez.[emp_id] WHERE m.[keep] = 1; " +
        "SET @moved = (SELECT COUNT(*) FROM @m); " +
        "INSERT INTO [dbo].[emp_zip] ([zip], [state], [emp_id], [fips], [last_update_userid], [last_update_dt]) " +
        "SELECT d.[zip], d.[state], @employeeId, d.[fips], @userId, @now " +
        "FROM (SELECT r.[zip], r.[state], r.[fips], ROW_NUMBER() OVER (PARTITION BY r.[zip] ORDER BY r.[state], r.[fips]) AS [n] FROM @r r) d " +
        "WHERE d.[n] = 1 AND NOT EXISTS (SELECT 1 FROM [dbo].[emp_zip] own WHERE own.[zip] = d.[zip] AND own.[emp_id] = @employeeId); " +
        "SET @added = @@ROWCOUNT; ";

    private const string Outcome =
        "SELECT @status AS [Status], @added AS [Added], @moved AS [Moved], @zip AS [Zip], @state AS [State];";

    private const string CandidateColumns =
        "RTRIM(c.[zip]) AS Zip, RTRIM(c.[state]) AS State, RTRIM(c.[fips]) AS Fips, RTRIM(c.[county]) AS County, RTRIM(c.[city]) AS City, " +
        "RTRIM(c.[area_cd]) AS AreaCode, CAST(e.[zone] AS int) AS Zone, c.[emp_id] AS EmployeeId, " +
        "CASE WHEN c.[emp_id] IS NULL THEN NULL ELSE RTRIM(e.[emp_last_name]) + ',' + RTRIM(e.[emp_first_name]) END AS EmployeeName";

    // ---- Lists ----

    public Task<IReadOnlyList<TechnicianOption>> GetTechniciansAsync(string? idPrefix, IReadOnlyCollection<int>? employeeIds, CancellationToken ct = default)
    {
        if (employeeIds is { Count: 0 })
        {
            return Task.FromResult<IReadOnlyList<TechnicianOption>>([]);
        }

        var top = employeeIds is null ? $"TOP ({MaxTechnicians}) " : string.Empty;
        var byId = employeeIds is null ? string.Empty : "AND e.[emp_id] IN @employeeIds ";
        var prefix = Ansi(idPrefix is null ? null : idPrefix + "%", 12);
        object parameters = employeeIds is null ? new { idPrefix = prefix } : new { idPrefix = prefix, employeeIds = employeeIds.ToArray() };
        return dapper.QueryAsync<TechnicianOption>(
            $"SELECT {top}e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) + ', ' + RTRIM(e.[emp_first_name]) AS EmployeeName, " +
            "RTRIM(e.[emp_state]) AS State, CAST(e.[zone] AS int) AS Zone FROM [dbo].[employee] e " +
            $"WHERE {ActiveTechnician} AND (@idPrefix IS NULL OR CONVERT(varchar(11), e.[emp_id]) LIKE @idPrefix) {byId}" +
            "ORDER BY e.[emp_last_name], e.[emp_first_name], e.[emp_id];",
            parameters,
            ct: ct);
    }

    public Task<IReadOnlyList<string>> GetAreaCodesAsync(string country, string state, CancellationToken ct = default) =>
        dapper.QueryAsync<string>(
            IsUnitedStates(country)
                ? "SELECT DISTINCT RTRIM([area_cd]) AS [area_cd] FROM [dbo].[zipcode_us] WHERE [state] = @state AND [area_cd] <> '' ORDER BY [area_cd];"
                : "SELECT DISTINCT RTRIM([area_cd]) AS [area_cd] FROM [dbo].[zipcode_canada] WHERE [state] = @state AND [area_cd] IS NOT NULL AND [area_cd] <> '' ORDER BY [area_cd];",
            new { state = Ansi(state, 3) },
            ct: ct);

    public Task<IReadOnlyList<string>> GetCountiesAsync(string state, CancellationToken ct = default) =>
        dapper.QueryAsync<string>(
            "SELECT DISTINCT RTRIM(f.[county]) AS [county] FROM [dbo].[zipcode_us] zu INNER JOIN [dbo].[fips] f ON f.[fips] = zu.[fips] " +
            "WHERE zu.[state] = @state ORDER BY [county];",
            new { state = Ansi(state, 3) },
            ct: ct);

    public Task<IReadOnlyList<string>> GetCitiesAsync(string country, string state, CancellationToken ct = default) =>
        dapper.QueryAsync<string>(
            IsUnitedStates(country)
                ? "SELECT DISTINCT RTRIM([city]) AS [city] FROM [dbo].[zipcode_us] WHERE [state] = @state ORDER BY [city];"
                : "SELECT DISTINCT RTRIM([city]) AS [city] FROM [dbo].[zipcode_canada] WHERE [state] = @state ORDER BY [city];",
            new { state = Ansi(state, 3) },
            ct: ct);

    // ---- Grids ----

    public async Task<PagedResult<AssignedZipCodeDto>> GetAssignedAsync(
        int employeeId, string country, string sort, bool descending, int page, int pageSize, CancellationToken ct = default)
    {
        var us = IsUnitedStates(country);
        var where = us
            ? "WHERE ez.[emp_id] = @employeeId AND EXISTS (SELECT 1 FROM [dbo].[zipcode_us] x WHERE x.[zip] = ez.[zip]) "
            : "WHERE ez.[emp_id] = @employeeId AND EXISTS (SELECT 1 FROM [dbo].[zipcode_canada] x WHERE x.[zip] = ez.[zip]) ";
        var from = us
            ? "FROM [dbo].[emp_zip] ez LEFT JOIN [dbo].[fips] f ON f.[fips] = ez.[fips] " +
              "OUTER APPLY (SELECT TOP (1) zu.[area_cd] FROM [dbo].[zipcode_us] zu WHERE zu.[zip] = ez.[zip] " +
              "ORDER BY CASE WHEN zu.[state] = ez.[state] AND zu.[fips] = ez.[fips] THEN 0 ELSE 1 END, zu.[area_cd]) a "
            : "FROM [dbo].[emp_zip] ez LEFT JOIN [dbo].[employee] e ON e.[emp_id] = ez.[emp_id] " +
              "OUTER APPLY (SELECT TOP (1) zc.[city], zc.[area_cd] FROM [dbo].[zipcode_canada] zc WHERE zc.[zip] = ez.[zip] " +
              "ORDER BY CASE WHEN zc.[state] = ez.[state] THEN 0 ELSE 1 END, zc.[city]) a ";
        var columns = us
            ? "RTRIM(ez.[zip]) AS Zip, RTRIM(ez.[state]) AS State, RTRIM(ez.[fips]) AS Fips, RTRIM(f.[county]) AS County, " +
              "CAST(NULL AS varchar(35)) AS City, RTRIM(a.[area_cd]) AS AreaCode, CAST(f.[zone] AS int) AS Zone, "
            : "RTRIM(ez.[zip]) AS Zip, RTRIM(ez.[state]) AS State, CAST(NULL AS varchar(5)) AS Fips, CAST(NULL AS varchar(25)) AS County, " +
              "RTRIM(a.[city]) AS City, RTRIM(a.[area_cd]) AS AreaCode, CAST(e.[zone] AS int) AS Zone, ";
        var primary = sort switch
        {
            ZipCodeSort.Zone => us ? "f.[zone]" : "e.[zone]",
            ZipCodeSort.Fips when us => "ez.[fips]",
            ZipCodeSort.County when us => "f.[county]",
            ZipCodeSort.City when !us => "a.[city]",
            ZipCodeSort.State => "ez.[state]",
            ZipCodeSort.AreaCode => "a.[area_cd]",
            _ => "ez.[zip]"
        };

        var parameters = new { employeeId, skip = (page - 1) * pageSize, take = pageSize };
        var total = await dapper.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM [dbo].[emp_zip] ez {where};", parameters, ct: ct);
        var items = await dapper.QueryAsync<AssignedZipCodeDto>(
            $"SELECT {columns}ez.[last_update_userid] AS LastUpdateUserId, ez.[last_update_dt] AS LastUpdateDate, ez.[curr_timestamp] AS RowVersion " +
            $"{from}{where}ORDER BY {OrderList(primary, descending, ["ez.[zip]"])} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;",
            parameters,
            ct: ct);
        return new PagedResult<AssignedZipCodeDto>(items, page, pageSize, total);
    }

    public async Task<PagedResult<ZipCodeCandidateDto>> GetCandidatesAsync(
        ZipCodeCriteria criteria, string sort, bool descending, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var us = criteria.IsUnitedStates;
        var primary = sort switch
        {
            ZipCodeSort.Zone => "e.[zone]",
            ZipCodeSort.Fips when us => "c.[fips]",
            ZipCodeSort.County when us => "c.[county]",
            ZipCodeSort.City when !us => "c.[city]",
            ZipCodeSort.State => "c.[state]",
            ZipCodeSort.AreaCode => "c.[area_cd]",
            ZipCodeSort.EmployeeId => "c.[emp_id]",
            ZipCodeSort.EmployeeName => "e.[emp_last_name]",
            _ => "c.[zip]"
        };
        string[] tiebreakers = us
            ? ["c.[zip]", "c.[state]", "c.[fips]", "c.[county]", "c.[area_cd]", "c.[emp_id]"]
            : ["c.[zip]", "c.[state]", "c.[city]", "c.[area_cd]", "c.[emp_id]"];

        var parameters = CriteriaParameters(criteria);
        parameters.Add("skip", (page - 1) * pageSize);
        parameters.Add("take", pageSize);
        var cte = CandidateCte(criteria);
        var total = await dapper.ExecuteScalarAsync<int>($"{cte}SELECT COUNT(*) FROM c;", parameters, ct: ct);
        var items = await dapper.QueryAsync<ZipCodeCandidateDto>(
            $"{cte}SELECT {CandidateColumns} FROM c LEFT JOIN [dbo].[employee] e ON e.[emp_id] = c.[emp_id] " +
            $"ORDER BY {OrderList(primary, descending, tiebreakers)} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;",
            parameters,
            ct: ct);
        return new PagedResult<ZipCodeCandidateDto>(items, page, pageSize, total);
    }

    public async Task<PagedResult<UnassignedZipCodeDto>> GetUnassignedAsync(UnassignedZipCriteria criteria, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var us = IsUnitedStates(criteria.Country);
        var parameters = new DynamicParameters(new { skip = (page - 1) * pageSize, take = pageSize });
        var filter = string.Empty;
        if (criteria is { Column: { } column, Operator: { } comparison, Value: { } value })
        {
            filter = $"AND {UnassignedColumn(us, column)} {Comparison(comparison)} @value ";
            if (column == UnassignedZipColumn.Zone)
            {
                parameters.Add("value", int.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture));
            }
            else
            {
                parameters.Add("value", Ansi(value, 35));
            }
        }

        // Legacy v_UnAssignedUS and v_UnAssignedCA: the zip codes no technician has, one row per displayed column set.
        var source = us
            ? "SELECT DISTINCT zu.[zip], zu.[state], zu.[fips], f.[zone], zu.[area_cd] FROM [dbo].[zipcode_us] zu " +
              $"INNER JOIN [dbo].[fips] f ON f.[fips] = zu.[fips] WHERE NOT {HasTechnician("zu.[zip]")} {filter}"
            : "SELECT DISTINCT zc.[zip], zc.[state], CAST(NULL AS varchar(5)) AS [fips], CAST(NULL AS smallint) AS [zone], zc.[area_cd] " +
              $"FROM [dbo].[zipcode_canada] zc WHERE NOT {HasTechnician("zc.[zip]")} {filter}";
        var order = us ? "u.[zip], u.[state], u.[fips], u.[area_cd]" : "u.[zip], u.[state], u.[area_cd]";
        var total = await dapper.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM ({source}) u;", parameters, ct: ct);
        var items = await dapper.QueryAsync<UnassignedZipCodeDto>(
            "SELECT RTRIM(u.[zip]) AS Zip, RTRIM(u.[state]) AS State, RTRIM(u.[fips]) AS Fips, CAST(u.[zone] AS int) AS Zone, RTRIM(u.[area_cd]) AS AreaCode " +
            $"FROM ({source}) u ORDER BY {order} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;",
            parameters,
            ct: ct);
        return new PagedResult<UnassignedZipCodeDto>(items, page, pageSize, total);
    }

    // ---- Writes ----

    public Task<ZipWriteOutcome> AssignAsync(string country, int employeeId, IReadOnlyList<ZipCodeRow> rows, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var parameters = new DynamicParameters(new { employeeId, userId });
        parameters.Add("rows", RowsXml(rows), DbType.Xml);
        return Translate(async () => (await dapper.QueryAsync<ZipWriteOutcome>(
            Variables + RowsFromXml +
            $"SELECT TOP (1) @zip = r.[zip], @state = r.[state] FROM @r r WHERE NOT {KnownZip(country)} ORDER BY r.[zip]; " +
            "IF @zip IS NOT NULL BEGIN SET @status = 3; END " +
            // The procedure's concurrency check: a row read with an employee must still be there, and a zip code read as
            // unassigned must still have no technician.
            "ELSE IF EXISTS (SELECT 1 FROM @r r WHERE r.[emp_id] IS NOT NULL AND NOT EXISTS " +
            "(SELECT 1 FROM [dbo].[emp_zip] ez WHERE ez.[zip] = r.[zip] AND ez.[emp_id] = r.[emp_id])) " +
            $"OR EXISTS (SELECT 1 FROM @r r WHERE r.[emp_id] IS NULL AND {HasTechnician("r.[zip]")}) BEGIN SET @status = 2; END " +
            $"ELSE BEGIN {MoveAndAdd}END " +
            Outcome,
            parameters,
            ct: ct)).Single());
    }

    public Task<ZipWriteOutcome> AssignMatchingAsync(ZipCodeCriteria criteria, int employeeId, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var parameters = CriteriaParameters(criteria);
        parameters.Add("employeeId", employeeId);
        parameters.Add("userId", userId);
        return Translate(async () => (await dapper.QueryAsync<ZipWriteOutcome>(
            Variables +
            $"{CandidateCte(criteria)}INSERT INTO @r ([zip], [state], [fips], [emp_id]) SELECT DISTINCT c.[zip], c.[state], c.[fips], c.[emp_id] FROM c; " +
            MoveAndAdd +
            Outcome,
            parameters,
            ct: ct)).Single());
    }

    public Task<ZipWriteOutcome> ReassignAsync(int employeeId, int newEmployeeId, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(rowVersion);

        var parameters = new DynamicParameters(new { employeeId, newEmployeeId, userId });
        parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
        return Translate(async () => (await dapper.QueryAsync<ZipWriteOutcome>(
            "DECLARE @now datetime = GETDATE(), @status int = 0, @moved int = 0; " +
            "IF NOT EXISTS (SELECT 1 FROM [dbo].[emp_zip] WHERE [emp_id] = @employeeId) BEGIN SET @status = 1; END " +
            "ELSE IF NOT EXISTS (SELECT 1 FROM [dbo].[emp_zip] WHERE [emp_id] = @employeeId AND [curr_timestamp] = @rowVersion) BEGIN SET @status = 2; END " +
            "ELSE BEGIN " +
            // A zip code the new technician already has stays with the new technician; the other rows move.
            "DELETE ez FROM [dbo].[emp_zip] ez WHERE ez.[emp_id] = @employeeId " +
            "AND EXISTS (SELECT 1 FROM [dbo].[emp_zip] own WHERE own.[zip] = ez.[zip] AND own.[emp_id] = @newEmployeeId); " +
            "SET @moved = @@ROWCOUNT; " +
            "UPDATE [dbo].[emp_zip] SET [emp_id] = @newEmployeeId, [last_update_userid] = @userId, [last_update_dt] = @now WHERE [emp_id] = @employeeId; " +
            "SET @moved = @moved + @@ROWCOUNT; " +
            "END " +
            "SELECT @status AS [Status], 0 AS [Added], @moved AS [Moved], CAST(NULL AS varchar(9)) AS [Zip], CAST(NULL AS varchar(3)) AS [State];",
            parameters,
            ct: ct)).Single());
    }

    public Task<int> EraseAsync(int employeeId, string country, ZipCodeCriteria? criteria, CancellationToken ct = default)
    {
        var table = IsUnitedStates(country) ? "[dbo].[zipcode_us]" : "[dbo].[zipcode_canada]";
        var parameters = criteria is null ? new DynamicParameters() : CriteriaParameters(criteria);
        parameters.Add("employeeId", employeeId);
        var sql = criteria?.Option switch
        {
            null => $"DELETE FROM [dbo].[emp_zip] WHERE [emp_id] = @employeeId AND [zip] IN (SELECT x.[zip] FROM {table} x);",
            ZipAssignmentOption.State => "DELETE FROM [dbo].[emp_zip] WHERE [emp_id] = @employeeId AND [state] IN @states;",
            ZipAssignmentOption.AreaCode =>
                "DELETE FROM [dbo].[emp_zip] WHERE [emp_id] = @employeeId AND [state] IN @states " +
                $"AND [zip] IN (SELECT x.[zip] FROM {table} x WHERE x.[state] IN @states AND x.[area_cd] IN @areaCodes);",
            ZipAssignmentOption.County =>
                "DELETE ez FROM [dbo].[emp_zip] ez INNER JOIN [dbo].[fips] f ON f.[fips] = ez.[fips] " +
                "WHERE ez.[emp_id] = @employeeId AND ez.[state] IN @states AND f.[county] IN @counties;",
            ZipAssignmentOption.City =>
                "DELETE FROM [dbo].[emp_zip] WHERE [emp_id] = @employeeId AND [state] IN @states " +
                $"AND [zip] IN (SELECT x.[zip] FROM {table} x WHERE x.[state] IN @states AND x.[city] IN @cities);",
            ZipAssignmentOption.ZipCodeBlock =>
                "DELETE FROM [dbo].[emp_zip] WHERE [emp_id] = @employeeId AND [zip] >= @zipFrom AND [zip] <= @zipThru " +
                $"AND [zip] IN (SELECT x.[zip] FROM {table} x);",
            _ => throw new ArgumentException("Unknown assignment option.", nameof(criteria))
        };

        return Translate(() => dapper.ExecuteAsync(sql, parameters, ct: ct));
    }

    public Task<ZipWriteOutcome> AddUnassignedAsync(string country, IReadOnlyList<ZipCodeRow> rows, int userId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var parameters = new DynamicParameters(new { userId });
        parameters.Add("rows", RowsXml(rows), DbType.Xml);
        return Translate(async () => (await dapper.QueryAsync<ZipWriteOutcome>(
            Variables + RowsFromXml +
            $"SELECT TOP (1) @zip = r.[zip], @state = r.[state] FROM @r r WHERE NOT {KnownZip(country)} ORDER BY r.[zip]; " +
            "IF @zip IS NOT NULL BEGIN SET @status = 3; END " +
            $"ELSE IF EXISTS (SELECT 1 FROM @r r WHERE {HasTechnician("r.[zip]")}) BEGIN SET @status = 2; END " +
            "ELSE BEGIN " +
            "INSERT INTO [dbo].[emp_zip] ([zip], [state], [emp_id], [fips], [last_update_userid], [last_update_dt]) " +
            "SELECT d.[zip], d.[state], d.[emp_id], d.[fips], @userId, @now " +
            "FROM (SELECT r.[zip], r.[state], r.[fips], r.[emp_id], ROW_NUMBER() OVER (PARTITION BY r.[zip], r.[emp_id] ORDER BY r.[state], r.[fips]) AS [n] " +
            "FROM @r r WHERE r.[emp_id] IS NOT NULL) d " +
            "WHERE d.[n] = 1 AND NOT EXISTS (SELECT 1 FROM [dbo].[emp_zip] own WHERE own.[zip] = d.[zip] AND own.[emp_id] = d.[emp_id]); " +
            "SET @added = @@ROWCOUNT; " +
            "END " +
            Outcome,
            parameters,
            ct: ct)).Single());
    }

    // ---- Helpers ----

    /// <summary>The zip codes of the filter (legacy RETRIEVE_* queries) as c: one row per zip code row and employee that has it.</summary>
    private static string CandidateCte(ZipCodeCriteria criteria) => criteria.IsUnitedStates
        ? "WITH z AS (SELECT DISTINCT zu.[zip], zu.[state], zu.[fips], f.[county], zu.[area_cd] FROM [dbo].[zipcode_us] zu " +
          $"INNER JOIN [dbo].[fips] f ON f.[fips] = zu.[fips] WHERE {Criteria(criteria)}), " +
          "c AS (SELECT z.[zip], z.[state], z.[fips], z.[county], CAST(NULL AS varchar(35)) AS [city], z.[area_cd], ez.[emp_id] " +
          "FROM z LEFT JOIN [dbo].[emp_zip] ez ON ez.[zip] = z.[zip] AND ez.[state] = z.[state]) "
        : $"WITH z AS (SELECT DISTINCT zc.[zip], zc.[state], zc.[city], zc.[area_cd] FROM [dbo].[zipcode_canada] zc WHERE {Criteria(criteria)}), " +
          "c AS (SELECT z.[zip], z.[state], CAST(NULL AS varchar(5)) AS [fips], CAST(NULL AS varchar(25)) AS [county], z.[city], z.[area_cd], ez.[emp_id] " +
          "FROM z LEFT JOIN [dbo].[emp_zip] ez ON ez.[zip] = z.[zip] AND ez.[state] = z.[state]) ";

    /// <summary>The WHERE of an Assignment Option over zipcode_us zu (with fips f) or zipcode_canada zc.</summary>
    private static string Criteria(ZipCodeCriteria criteria) => (criteria.IsUnitedStates, criteria.Option) switch
    {
        (true, ZipAssignmentOption.State) => "zu.[state] IN @states",
        (true, ZipAssignmentOption.AreaCode) => "zu.[state] IN @states AND zu.[area_cd] IN @areaCodes",
        (true, ZipAssignmentOption.County) => "zu.[state] IN @states AND f.[county] IN @counties",
        (true, ZipAssignmentOption.City) => "zu.[state] IN @states AND zu.[city] IN @cities",
        (true, ZipAssignmentOption.ZipCodeBlock) => "zu.[zip] >= @zipFrom AND zu.[zip] <= @zipThru",
        (false, ZipAssignmentOption.State) => "zc.[state] IN @states",
        (false, ZipAssignmentOption.AreaCode) => "zc.[state] IN @states AND zc.[area_cd] IN @areaCodes",
        (false, ZipAssignmentOption.City) => "zc.[state] IN @states AND zc.[city] IN @cities",
        (false, ZipAssignmentOption.ZipCodeBlock) => "zc.[zip] >= @zipFrom AND zc.[zip] <= @zipThru",
        _ => throw new ArgumentException("Unknown assignment option.", nameof(criteria))
    };

    /// <summary>The parameters the criteria reference: the lists expand to one ansi parameter per value.</summary>
    private static DynamicParameters CriteriaParameters(ZipCodeCriteria criteria)
    {
        var parameters = new DynamicParameters();
        if (criteria.Option == ZipAssignmentOption.ZipCodeBlock)
        {
            parameters.Add("zipFrom", Ansi(criteria.ZipFrom, 6));
            parameters.Add("zipThru", Ansi(criteria.ZipThru, 6));
            return parameters;
        }

        parameters.Add("states", criteria.States.Select(s => Ansi(s, 3)).ToList());
        switch (criteria.Option)
        {
            case ZipAssignmentOption.AreaCode:
                parameters.Add("areaCodes", criteria.AreaCodes.Select(a => Ansi(a, 3)).ToList());
                break;
            case ZipAssignmentOption.County:
                parameters.Add("counties", criteria.Counties.Select(c => Ansi(c, 25)).ToList());
                break;
            case ZipAssignmentOption.City:
                parameters.Add("cities", criteria.Cities.Select(c => Ansi(c, 35)).ToList());
                break;
        }

        return parameters;
    }

    /// <summary>The zip code of @r row r is a zip code of the country (USA with its state and fips, Canada with its province).</summary>
    private static string KnownZip(string country) => IsUnitedStates(country)
        ? "EXISTS (SELECT 1 FROM [dbo].[zipcode_us] zu WHERE zu.[zip] = r.[zip] AND zu.[state] = r.[state] AND zu.[fips] = r.[fips])"
        : "(r.[fips] IS NULL AND EXISTS (SELECT 1 FROM [dbo].[zipcode_canada] zc WHERE zc.[zip] = r.[zip] AND zc.[state] = r.[state]))";

    private static string HasTechnician(string zipColumn) => string.Format(CultureInfo.InvariantCulture, TechnicianHasZip, zipColumn);

    private static string UnassignedColumn(bool us, string column) => (us, column) switch
    {
        (true, UnassignedZipColumn.Zip) => "zu.[zip]",
        (true, UnassignedZipColumn.Zone) => "f.[zone]",
        (true, UnassignedZipColumn.Fips) => "zu.[fips]",
        (true, UnassignedZipColumn.State) => "zu.[state]",
        (true, UnassignedZipColumn.AreaCode) => "zu.[area_cd]",
        (false, UnassignedZipColumn.Zip) => "zc.[zip]",
        (false, UnassignedZipColumn.State) => "zc.[state]",
        (false, UnassignedZipColumn.City) => "zc.[city]",
        (false, UnassignedZipColumn.AreaCode) => "zc.[area_cd]",
        _ => throw new ArgumentException("Unknown column.", nameof(column))
    };

    private static string Comparison(string comparison) => comparison switch
    {
        UnassignedZipOperator.Equal => "=",
        UnassignedZipOperator.GreaterThan => ">",
        UnassignedZipOperator.LessThan => "<",
        UnassignedZipOperator.GreaterOrEqual => ">=",
        UnassignedZipOperator.LessOrEqual => "<=",
        UnassignedZipOperator.NotEqual => "<>",
        _ => throw new ArgumentException("Unknown operator.", nameof(comparison))
    };

    /// <summary>"primary [DESC], tiebreakers": SQL Server rejects a column listed twice in ORDER BY.</summary>
    private static string OrderList(string primary, bool descending, IEnumerable<string> tiebreakers) =>
        string.Join(", ", new[] { primary + (descending ? " DESC" : string.Empty) }.Concat(tiebreakers.Where(t => t != primary)));

    /// <summary>The row list as the xml parameter of the write batches (attribute values are escaped by XAttribute).</summary>
    internal static string RowsXml(IEnumerable<ZipCodeRow> rows) =>
        new XElement(
                "rows",
                rows.Select(r => new XElement(
                    "r",
                    new XAttribute("z", r.Zip),
                    new XAttribute("s", r.State),
                    r.Fips is null ? null : new XAttribute("f", r.Fips),
                    r.EmployeeId is { } id ? new XAttribute("e", id.ToString(CultureInfo.InvariantCulture)) : null)))
            .ToString(SaveOptions.DisableFormatting);

    private static bool IsUnitedStates(string country) => country == "US";

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    /// <summary>SQL errors as the application's exceptions (duplicate key, foreign key, legacy concurrency error 50010).</summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (Is(ex, 2601, 2627))
        {
            throw new DuplicateKeyException("A zip code is already assigned to the technician.", ex);
        }
        catch (SqlException ex) when (Is(ex, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", ex);
        }
        catch (SqlException ex) when (ex.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The zip codes were changed since they were read.", ex);
        }
    }

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));
}
