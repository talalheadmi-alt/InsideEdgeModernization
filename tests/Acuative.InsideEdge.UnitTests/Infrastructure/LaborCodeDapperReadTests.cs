using System.Data;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Repositories;
using Acuative.InsideEdge.UnitTests.Infrastructure.Sql;
using Dapper;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>
/// The reads of the Labor Codes screen fill every field of their result types (the SQL reads from sample rows keyed by
/// legacy column names, the LINQ reads from prepared rows), the search sends the legacy conditions and order with
/// parameters only, and the labor rate writes send the legacy statements.
/// </summary>
public sealed class LaborCodeDapperReadTests
{
    private static readonly DateTime Updated = new(2024, 5, 6, 7, 8, 9);
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];

    [Fact]
    public async Task The_search_fills_every_column_of_the_list_and_the_updater_name()
    {
        var rows = SqlBaseline.Rows(new
        {
            LaborCd = "T-INSTALL-01", LaborDesc = "INSTALL A ROUTER", LaborTypeCd = "SRV", LaborTypeDesc = "SERVICE", LaborClassCd = "IN",
            LaborClassDesc = "INSTALLATION", TaxCdType = "INSTALL-NO-HDW-SALE", ListPrice = 150.25m, Etc = 1.5m, NumOfTrips = (short)2,
            ActiveInd = "Y", CommonInd = "N", RestrictedInd = "Y", LastUpdateUserId = 7, LastUpdateDt = Updated,
        });
        var dapper = new RecordingDapperContext([1, rows, TestModel.EmployeeSeven()]);
        using var context = dapper.CreateContext();

        var page = await new LaborCodeQueries(context).SearchAsync(new LaborCodeSearch { PageSize = 25 });

        Assert.Equal(1, page.TotalCount);
        var row = Assert.Single(page.Items);
        Assert.Equal("T-INSTALL-01", row.LaborCd);
        Assert.Equal("INSTALL A ROUTER", row.LaborDesc);
        Assert.Equal("SRV", row.LaborTypeCd);
        Assert.Equal("SERVICE", row.LaborTypeDesc);
        Assert.Equal("IN", row.LaborClassCd);
        Assert.Equal("INSTALLATION", row.LaborClassDesc);
        Assert.Equal("INSTALL-NO-HDW-SALE", row.TaxCdType);
        Assert.Equal(150.25m, row.ListPrice);
        Assert.Equal(1.5m, row.Etc);
        Assert.Equal((short)2, row.NumOfTrips);
        Assert.Equal("Y", row.ActiveInd);
        Assert.Equal("N", row.CommonInd);
        Assert.Equal("Y", row.RestrictedInd);
        Assert.Equal(7, row.LastUpdateUserId);
        Assert.Equal(Updated, row.LastUpdateDt);
        Assert.Equal("7 - Doe, John", row.LastUpdateUserName);
    }

    [Theory]
    [InlineData(LaborCodeText.SearchByCode, "[l].[labor_cd] LIKE @text ESCAPE '\\'", "ORDER BY [l].[labor_cd] OFFSET")]
    [InlineData(LaborCodeText.SearchByDescription, "[l].[labor_desc] LIKE @text ESCAPE '\\'", "ORDER BY [l].[labor_desc], [l].[labor_cd] OFFSET")]
    public async Task The_text_search_matches_the_first_letters_like_the_legacy_search_control(string mode, string condition, string order)
    {
        var commands = await SearchAsync(new LaborCodeSearch { SearchBy = mode, Text = " 50%_off[ ", ActiveOnly = true, Page = 3, PageSize = 25 });

        Assert.Contains($"WHERE {condition} AND [l].[active_ind] = 'Y'", commands[0].Text);
        Assert.Contains($"WHERE {condition} AND [l].[active_ind] = 'Y'", commands[1].Text);
        Assert.Contains(order, commands[1].Text);
        Assert.Contains(commands[0].Parameters, p => p.StartsWith("@text Input VarChar ", StringComparison.Ordinal) && p.EndsWith("= \"50\\\\%\\\\_off\\\\[%\"", StringComparison.Ordinal));
        Assert.Contains(commands[1].Parameters, p => p.EndsWith("= Int32 50", StringComparison.Ordinal));
        Assert.Contains(commands[1].Parameters, p => p.EndsWith("= Int32 25", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_class_search_lists_the_codes_of_one_class_like_the_legacy_labor_class_window()
    {
        var commands = await SearchAsync(new LaborCodeSearch { SearchBy = LaborCodeText.SearchByClass, LaborClassCd = "IN" });

        Assert.Contains("WHERE [l].[labor_class_cd] = @laborClass", commands[0].Text);
        Assert.Contains("@laborClass Input VarChar size=3 precision=0 scale=0 = \"IN\"", commands[0].Parameters);
        Assert.Contains("ORDER BY [l].[labor_cd] OFFSET", commands[1].Text);
    }

    [Fact]
    public async Task Every_sortable_field_has_a_column_and_the_code_breaks_ties()
    {
        foreach (var field in LaborCodeText.SortFields)
        {
            var commands = await SearchAsync(new LaborCodeSearch { SortBy = field, Descending = true });

            Assert.Matches(field == "laborCd" ? @"ORDER BY \[l\]\.\[labor_cd\] DESC OFFSET" : @"ORDER BY \[l\d?\]\.\[\w+\] DESC, \[l\]\.\[labor_cd\] OFFSET", commands[1].Text);
        }

        Assert.Equal(LaborCodeText.SortFields.Order(), LaborCodeQueries.SortFields.Order());
    }

    [Fact]
    public async Task A_labor_code_read_by_key_fills_every_column_and_the_display_names()
    {
        var dapper = new TableDapperContext()
            .Add("labor",
                ("labor_cd", "T-INSTALL-01"), ("labor_type_cd", "SRV"), ("labor_desc", "INSTALL A ROUTER"), ("list_price", 150.25m),
                ("active_ind", "Y"), ("num_of_trips", (short)2), ("etc", 1.5m), ("comments", "Call first"), ("common_ind", "N"),
                ("labor_class_cd", "IN"), ("restricted_ind", "Y"), ("last_update_userid", 7), ("last_update_dt", Updated),
                ("curr_timestamp", Version), ("tax_cd_type", "INSTALL-NO-HDW-SALE"));
        using var context = TestModel.WithRows(
            SqlBaseline.Rows(new { Code = "SRV", Description = "SERVICE" }),
            SqlBaseline.Rows(new { Code = "IN", Description = "INSTALLATION" }),
            SqlBaseline.Rows(new { Code = "INSTALL-NO-HDW-SALE", Description = "INSTALLATION (NO HARDWARE SALE)" }),
            TestModel.EmployeeSeven());

        var row = await new LaborCodeReadRepository(context, dapper).GetByKeyAsync<LaborCodeDto>(["T-INSTALL-01"]);

        Assert.NotNull(row);
        Assert.Equal("T-INSTALL-01", row.LaborCd);
        Assert.Equal("SRV", row.LaborTypeCd);
        Assert.Equal("INSTALL A ROUTER", row.LaborDesc);
        Assert.Equal(150.25m, row.ListPrice);
        Assert.Equal("Y", row.ActiveInd);
        Assert.Equal((short)2, row.NumOfTrips);
        Assert.Equal(1.5m, row.Etc);
        Assert.Equal("Call first", row.Comments);
        Assert.Equal("N", row.CommonInd);
        Assert.Equal("IN", row.LaborClassCd);
        Assert.Equal("Y", row.RestrictedInd);
        Assert.Equal("INSTALL-NO-HDW-SALE", row.TaxCdType);
        Assert.Equal(7, row.LastUpdateUserId);
        Assert.Equal(Updated, row.LastUpdateDt);
        Assert.Equal(Version, row.RowVersion);
        Assert.Equal("SERVICE", row.LaborTypeDesc);
        Assert.Equal("INSTALLATION", row.LaborClassDesc);
        Assert.Equal("INSTALLATION (NO HARDWARE SALE)", row.TaxCdTypeDesc);
        Assert.Equal("7 - Doe, John", row.LastUpdateUserName);
        Assert.Contains("FROM [dbo].[labor] WHERE [labor_cd] = @k0", dapper.Statements[0]);
        Assert.DoesNotContain("taxable_amt", dapper.Statements[0]);
    }

    [Fact]
    public async Task The_tax_code_dropdown_is_filled_from_its_aliases()
    {
        using var context = TestModel.WithRows(
            SqlBaseline.Rows(new { TaxCdType = "PROFESSIONAL-SVCS", TaxCd = "SP140000", TaxCdTypeDesc = "PROFESSIONAL SERVICES" }));

        var taxCodes = await new LaborCodeQueries(context).GetActiveTaxCodesAsync();

        Assert.Equal([new LaborTaxCodeOption("PROFESSIONAL-SVCS", "SP140000", "PROFESSIONAL SERVICES")], taxCodes);
    }

    [Fact]
    public async Task The_rates_and_the_contract_facts_are_filled_from_their_columns()
    {
        var dapper = new RecordingDapperContext(
        [
            SqlBaseline.Rows(new
            {
                DayId = 8, HourId = 24, StraightTimeRate = 335m, MinimumBillingHours = 4m, LastUpdateUserId = 7, LastUpdateDateTime = Updated,
                RowVersion = Version,
            }),
            SqlBaseline.Rows(new { ClientId = 19, ClientName = "AT&T SOLUTIONS", ContractCode = "ATTS001", ContractName = "PITNEY BOWES", IsFinalized = true }),
        ]);
        using var context = dapper.CreateContext();
        var queries = new LaborRateQueries(dapper, context);

        var rate = Assert.Single(await queries.GetRatesAsync(19, "ATTS001"));
        var facts = await queries.FindContractAsync(19, "ATTS001");

        Assert.Equal((8, 24, 335m, 4m, 7, Updated), (rate.DayId, rate.HourId, rate.StraightTimeRate, rate.MinimumBillingHours, rate.LastUpdateUserId, rate.LastUpdateDt));
        Assert.Equal(Version, rate.RowVersion);
        Assert.Equal(new LaborRateContractFacts(19, "AT&T SOLUTIONS", "ATTS001", "PITNEY BOWES", true), facts);
        Assert.Contains("ORDER BY [c].[hour_id], [c].[day_id]", SqlText.Normalize(dapper.Commands[0].Text));
    }

    [Fact]
    public async Task Save_changes_updates_matching_cells_inserts_missing_ones_and_refuses_changed_ones()
    {
        var dapper = new CapturingDapperContext { Scalars = new Queue<int>([1, 2, 0]) };
        using var context = TestModel.CreateContext();
        var store = new LaborRateQueries(dapper, context);
        LaborRateCellValues[] cells = [new(1, 9, 95.5m, 2m, Version), new(2, 9, 95.5m, 2m, null), new(3, 9, 95.5m, 2m, [1])];

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => store.SaveRatesAsync(19, "ATTS001", cells, 42));

        Assert.Equal(3, dapper.Commands.Count);
        var sql = SqlText.Normalize(dapper.Commands[0].Sql);
        var param = dapper.Commands[0].Param;
        Assert.StartsWith("IF EXISTS (SELECT 1 FROM [dbo].[cc_labor_rates] WITH (UPDLOCK, HOLDLOCK) WHERE [day_id] = @dayId AND [hour_id] = @hourId", sql);
        Assert.Contains("AND [curr_timestamp] = @rowVersion;", sql);
        Assert.Contains("[last_update_userid] = @userId, [last_update_dt] = GETDATE()", sql);
        Assert.Contains("INSERT INTO [dbo].[cc_labor_rates]", sql);
        var parameters = (DynamicParameters)param!;
        Assert.Equal((byte)1, parameters.Get<byte>("dayId"));
        Assert.Equal((byte)9, parameters.Get<byte>("hourId"));
        Assert.Equal(19, parameters.Get<int>("clientId"));
        Assert.Equal("ATTS001", parameters.Get<DbString>("contractCd").Value);
        Assert.Equal(95.5m, parameters.Get<decimal>("rate"));
        Assert.Equal(42, parameters.Get<int>("userId"));
        Assert.Equal(Version, parameters.Get<byte[]>("rowVersion"));
    }

    [Fact]
    public async Task Copy_replaces_the_rates_only_when_the_source_has_rates()
    {
        var dapper = new CapturingDapperContext { Scalars = new Queue<int>([192]) };

        using var context = TestModel.CreateContext();
        var copied = await new LaborRateQueries(dapper, context).CopyRatesAsync(19, "ATTS001", -1, "DEFAULT", 42);

        Assert.Equal(192, copied);
        var sql = SqlText.Normalize(Assert.Single(dapper.Commands).Sql);
        Assert.StartsWith("DECLARE @count int = (SELECT COUNT(*) FROM [dbo].[cc_labor_rates] WHERE [client_id] = @fromClientId AND [contract_cd] = @fromContractCd); IF @count > 0", sql);
        Assert.Contains("DELETE FROM [dbo].[cc_labor_rates] WHERE [client_id] = @clientId AND [contract_cd] = @contractCd;", sql);
        Assert.Contains("SELECT [day_id], [hour_id], @clientId, @contractCd, [straight_time_rate], [minimum_billing_hours], @userId, GETDATE()", sql);
    }

    /// <summary>The commands of a search that finds nothing (the count, then the page), their text normalized.</summary>
    private static async Task<IReadOnlyList<RecordedCommand>> SearchAsync(LaborCodeSearch search)
    {
        var dapper = new RecordingDapperContext([0]);
        using var context = dapper.CreateContext();
        await new LaborCodeQueries(context).SearchAsync(search);
        return [.. dapper.Commands.Select(c => c with { Text = SqlText.Normalize(c.Text) })];
    }

    /// <summary>Records every command; queries return no rows and scalars come from <see cref="Scalars"/> (0 when empty).</summary>
    private sealed class CapturingDapperContext : IDapperContext
    {
        public List<(string Sql, object? Param)> Commands { get; } = [];

        public Queue<int> Scalars { get; init; } = new();

        public Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
        {
            Commands.Add((sql, param));
            return Task.FromResult<IReadOnlyList<T>>([]);
        }

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
        {
            Commands.Add((sql, param));
            return Task.FromResult(default(T));
        }

        public Task<T?> ExecuteScalarAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
        {
            Commands.Add((sql, param));
            var value = Scalars.Count > 0 ? Scalars.Dequeue() : 0;
            return Task.FromResult((T?)(object)value);
        }

        public Task<int> ExecuteAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
        {
            Commands.Add((sql, param));
            return Task.FromResult(0);
        }

        public Task<IReadOnlyList<IReadOnlyList<dynamic>>> QueryResultSetsAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
        {
            Commands.Add((sql, param));
            return Task.FromResult<IReadOnlyList<IReadOnlyList<dynamic>>>([]);
        }
    }
}
