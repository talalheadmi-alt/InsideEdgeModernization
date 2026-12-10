using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;
using Dapper;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>The SQL of the Zip Code Assignment screen: values travel as parameters, never in the SQL text.</summary>
public sealed class ZipCodeAssignmentQueriesTests
{
    private const string Hostile = "TX'); DELETE FROM emp_zip; --";

    private readonly RecordingDapper _dapper = new();

    private ZipCodeAssignmentQueries Queries() => new(_dapper);

    private static ZipCodeCriteria Criteria(string country, string option, string state = "TX", string value = "DALLAS") =>
        new(country, option, [state], [value], [value], [value], "75001", "75099");

    [Fact]
    public async Task Filter_values_are_parameters_of_the_search()
    {
        await Queries().GetCandidatesAsync(Criteria("US", ZipAssignmentOption.City, Hostile, Hostile), ZipCodeSort.Zip, false, 2, 50);

        Assert.Equal(2, _dapper.Calls.Count);
        Assert.All(_dapper.Calls, call => Assert.DoesNotContain("DELETE", call.Sql, StringComparison.Ordinal));
        Assert.All(_dapper.Calls, call => Assert.Contains("zu.[city] IN @cities", call.Sql, StringComparison.Ordinal));
        var parameters = Assert.IsType<DynamicParameters>(_dapper.Calls[0].Param);
        Assert.Equal(Hostile, Assert.Single(parameters.Get<List<DbString>>("cities")).Value);
        Assert.Equal(Hostile, Assert.Single(parameters.Get<List<DbString>>("states")).Value);
        Assert.True(parameters.Get<List<DbString>>("states")[0].IsAnsi);
        Assert.Equal(50, parameters.Get<int>("skip"));
    }

    [Fact]
    public async Task A_sort_column_is_never_listed_twice_in_order_by()
    {
        await Queries().GetCandidatesAsync(Criteria("US", ZipAssignmentOption.State), ZipCodeSort.Zip, false, 1, 50);
        await Queries().GetCandidatesAsync(Criteria("US", ZipAssignmentOption.State), ZipCodeSort.State, true, 1, 50);
        await Queries().GetAssignedAsync(7, "US", ZipCodeSort.Zip, true, 1, 50);

        Assert.Contains("ORDER BY c.[zip], c.[state], c.[fips], c.[county], c.[area_cd], c.[emp_id] OFFSET", _dapper.Calls[1].Sql, StringComparison.Ordinal);
        Assert.Contains("ORDER BY c.[state] DESC, c.[zip], c.[fips], c.[county], c.[area_cd], c.[emp_id] OFFSET", _dapper.Calls[3].Sql, StringComparison.Ordinal);
        Assert.Contains("ORDER BY ez.[zip] DESC OFFSET", _dapper.Calls[5].Sql, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Canada_reads_and_erases_the_canadian_zip_codes()
    {
        await Queries().GetCandidatesAsync(Criteria("CA", ZipAssignmentOption.City, "ON", "TORONTO"), ZipCodeSort.Fips, false, 1, 50);
        await Queries().EraseAsync(7, "CA", null);
        await Queries().GetUnassignedAsync(new UnassignedZipCriteria("CA", UnassignedZipColumn.City, UnassignedZipOperator.Equal, "TORONTO"), 1, 50);

        Assert.All(_dapper.Calls, call => Assert.Contains("[dbo].[zipcode_canada]", call.Sql, StringComparison.Ordinal));
        Assert.All(_dapper.Calls, call => Assert.DoesNotContain("[dbo].[zipcode_us]", call.Sql, StringComparison.Ordinal));
        Assert.Contains("ORDER BY c.[zip], c.[state], c.[city]", _dapper.Calls[1].Sql, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Erasing_a_county_or_a_city_stays_in_the_selected_state()
    {
        await Queries().EraseAsync(7, "US", Criteria("US", ZipAssignmentOption.County));
        await Queries().EraseAsync(7, "US", Criteria("US", ZipAssignmentOption.City));
        await Queries().EraseAsync(7, "US", Criteria("US", ZipAssignmentOption.ZipCodeBlock));

        Assert.Contains("ez.[state] IN @states AND f.[county] IN @counties", _dapper.Calls[0].Sql, StringComparison.Ordinal);
        Assert.Contains("x.[state] IN @states AND x.[city] IN @cities", _dapper.Calls[1].Sql, StringComparison.Ordinal);
        Assert.Contains("[zip] >= @zipFrom AND [zip] <= @zipThru", _dapper.Calls[2].Sql, StringComparison.Ordinal);
        Assert.Equal("75001", Assert.IsType<DynamicParameters>(_dapper.Calls[2].Param).Get<DbString>("zipFrom").Value);
    }

    [Fact]
    public async Task Ticked_rows_travel_as_one_escaped_xml_parameter()
    {
        var outcome = await Queries().AssignAsync("US", 7, [new ZipCodeRow("750<1", "T&X", "48113", 9), new ZipCodeRow("75002", "TX", null, null)], 1);

        Assert.Equal(ZipWriteStatus.Done, outcome.Status);
        var call = Assert.Single(_dapper.Calls);
        Assert.DoesNotContain("750", call.Sql, StringComparison.Ordinal);
        Assert.Contains("FROM @rows.nodes('/rows/r')", call.Sql, StringComparison.Ordinal);
        var parameters = Assert.IsType<DynamicParameters>(call.Param);
        Assert.Equal(
            "<rows><r z=\"750&lt;1\" s=\"T&amp;X\" f=\"48113\" e=\"9\" /><r z=\"75002\" s=\"TX\" /></rows>",
            parameters.Get<string>("rows"));
        Assert.Contains("SELECT d.[zip], d.[state], @employeeId, d.[fips], @userId, @now", call.Sql, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_unassigned_zone_filter_is_a_number_and_text_filters_are_ansi()
    {
        await Queries().GetUnassignedAsync(new UnassignedZipCriteria("US", UnassignedZipColumn.Zone, UnassignedZipOperator.GreaterOrEqual, "4"), 1, 50);
        await Queries().GetUnassignedAsync(new UnassignedZipCriteria("US", UnassignedZipColumn.State, UnassignedZipOperator.NotEqual, Hostile), 1, 50);
        await Queries().GetUnassignedAsync(new UnassignedZipCriteria("US", null, null, null), 1, 50);

        Assert.Contains("AND f.[zone] >= @value", _dapper.Calls[0].Sql, StringComparison.Ordinal);
        Assert.Equal(4, Assert.IsType<DynamicParameters>(_dapper.Calls[0].Param).Get<int>("value"));
        Assert.Contains("AND zu.[state] <> @value", _dapper.Calls[2].Sql, StringComparison.Ordinal);
        Assert.Equal(Hostile, Assert.IsType<DynamicParameters>(_dapper.Calls[2].Param).Get<DbString>("value").Value);
        Assert.DoesNotContain("@value", _dapper.Calls[4].Sql, StringComparison.Ordinal);
        Assert.All(_dapper.Calls, c => Assert.DoesNotContain("DELETE", c.Sql, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Reassign_checks_the_row_version_read()
    {
        await Queries().ReassignAsync(7, 9, [0, 0, 0, 0, 0, 0, 7, 209], 1);

        var call = Assert.Single(_dapper.Calls);
        Assert.Contains("[emp_id] = @employeeId AND [curr_timestamp] = @rowVersion", call.Sql, StringComparison.Ordinal);
        Assert.Contains("SET [emp_id] = @newEmployeeId, [last_update_userid] = @userId, [last_update_dt] = @now", call.Sql, StringComparison.Ordinal);
        Assert.Equal(new byte[] { 0, 0, 0, 0, 0, 0, 7, 209 }, Assert.IsType<DynamicParameters>(call.Param).Get<byte[]>("rowVersion"));
    }

    [Fact]
    public async Task Technicians_are_active_employees_of_type_tech()
    {
        var none = await Queries().GetTechniciansAsync(null, []);
        await Queries().GetTechniciansAsync("101", null);

        Assert.Empty(none);
        var call = Assert.Single(_dapper.Calls);
        Assert.Contains("e.[active_ind] = 'Y'", call.Sql, StringComparison.Ordinal);
        Assert.Contains("t.[emp_type_cd] = 'TECH'", call.Sql, StringComparison.Ordinal);
        Assert.Contains("TOP (1000)", call.Sql, StringComparison.Ordinal);
        Assert.Contains("LIKE @idPrefix", call.Sql, StringComparison.Ordinal);
    }

    /// <summary>Records every command; writes report one changed row and the write batches a Done outcome.</summary>
    private sealed class RecordingDapper : IDapperContext
    {
        public List<(string Sql, object? Param)> Calls { get; } = [];

        public Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
        {
            Calls.Add((sql, param));
            IReadOnlyList<T> rows = typeof(T) == typeof(ZipWriteOutcome) ? [(T)(object)new ZipWriteOutcome(ZipWriteStatus.Done, 1, 0)] : [];
            return Task.FromResult(rows);
        }

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
        {
            Calls.Add((sql, param));
            return Task.FromResult(default(T));
        }

        public Task<T?> ExecuteScalarAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
        {
            Calls.Add((sql, param));
            return Task.FromResult(default(T));
        }

        public Task<int> ExecuteAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
        {
            Calls.Add((sql, param));
            return Task.FromResult(1);
        }
    }
}
