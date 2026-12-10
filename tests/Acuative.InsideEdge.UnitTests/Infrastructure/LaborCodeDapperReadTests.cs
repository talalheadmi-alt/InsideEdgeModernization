using System.Data;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;
using Dapper;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>
/// The Dapper reads of the Labor Codes screen fill every field of their result types (sample rows are keyed by legacy
/// column names), and the search and the labor rate writes send the legacy statements with parameters only.
/// </summary>
public sealed class LaborCodeDapperReadTests
{
    private static readonly DateTime Updated = new(2024, 5, 6, 7, 8, 9);
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];

    private static TableDapperContext WithEmployee() => new TableDapperContext()
        .Add("employee", ("emp_id", 7), ("emp_last_name", "Doe"), ("emp_first_name", "John"));

    [Fact]
    public async Task The_search_fills_every_column_of_the_list_and_the_updater_name()
    {
        var dapper = WithEmployee().Add("labor",
            ("labor_cd", "T-INSTALL-01"), ("labor_desc", "INSTALL A ROUTER"), ("labor_type_cd", "SRV"), ("labor_type_desc", "SERVICE"),
            ("labor_class_cd", "IN"), ("labor_class_desc", "INSTALLATION"), ("tax_cd_type", "INSTALL-NO-HDW-SALE"), ("list_price", 150.25m),
            ("etc", 1.5m), ("num_of_trips", (short)2), ("active_ind", "Y"), ("common_ind", "N"), ("restricted_ind", "Y"),
            ("last_update_userid", 7), ("last_update_dt", Updated));

        var page = await new LaborCodeQueries(dapper).SearchAsync(new LaborCodeSearch { PageSize = 25 });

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
    [InlineData(LaborCodeText.SearchByCode, "l.[labor_cd] LIKE @text ESCAPE '\\'", "ORDER BY l.[labor_cd] ASC OFFSET")]
    [InlineData(LaborCodeText.SearchByDescription, "l.[labor_desc] LIKE @text ESCAPE '\\'", "ORDER BY l.[labor_desc] ASC, l.[labor_cd] ASC OFFSET")]
    public async Task The_text_search_matches_the_first_letters_like_the_legacy_search_control(string mode, string condition, string order)
    {
        var dapper = new CapturingDapperContext();

        await new LaborCodeQueries(dapper).SearchAsync(new LaborCodeSearch { SearchBy = mode, Text = " 50%_off[ ", ActiveOnly = true, Page = 3, PageSize = 25 });

        var (count, countParameters) = dapper.Commands[0];
        var (select, parameters) = dapper.Commands[1];
        Assert.Equal($"SELECT COUNT(*) FROM [dbo].[labor] l WHERE {condition} AND l.[active_ind] = 'Y';", count);
        Assert.Contains($"WHERE {condition} AND l.[active_ind] = 'Y' {order}", select);
        Assert.Equal("50\\%\\_off\\[%", ((DynamicParameters)parameters!).Get<DbString>("text").Value);
        Assert.Same(countParameters, parameters);
        Assert.Equal(50, ((DynamicParameters)parameters!).Get<int>("skip"));
        Assert.Equal(25, ((DynamicParameters)parameters!).Get<int>("take"));
    }

    [Fact]
    public async Task The_class_search_lists_the_codes_of_one_class_like_the_legacy_labor_class_window()
    {
        var dapper = new CapturingDapperContext();

        await new LaborCodeQueries(dapper).SearchAsync(new LaborCodeSearch { SearchBy = LaborCodeText.SearchByClass, LaborClassCd = "IN" });

        Assert.Equal("SELECT COUNT(*) FROM [dbo].[labor] l WHERE l.[labor_class_cd] = @classCd;", dapper.Commands[0].Sql);
        Assert.Equal("IN", ((DynamicParameters)dapper.Commands[0].Param!).Get<DbString>("classCd").Value);
        Assert.Contains("ORDER BY l.[labor_cd] ASC OFFSET", dapper.Commands[1].Sql);
    }

    [Fact]
    public async Task Every_sortable_field_has_a_column_and_the_code_breaks_ties()
    {
        foreach (var field in LaborCodeText.SortFields)
        {
            var dapper = new CapturingDapperContext();
            await new LaborCodeQueries(dapper).SearchAsync(new LaborCodeSearch { SortBy = field, Descending = true });

            var column = LaborCodeQueries.SortColumns[field];
            var expected = field == "laborCd" ? $"ORDER BY {column} DESC OFFSET" : $"ORDER BY {column} DESC, l.[labor_cd] ASC OFFSET";
            Assert.Contains(expected, dapper.Commands[1].Sql);
        }

        Assert.Equal(LaborCodeText.SortFields.Order(), LaborCodeQueries.SortColumns.Keys.Order());
    }

    [Fact]
    public async Task A_labor_code_read_by_key_fills_every_column_and_the_display_names()
    {
        var dapper = WithEmployee()
            .Add("labor",
                ("labor_cd", "T-INSTALL-01"), ("labor_type_cd", "SRV"), ("labor_desc", "INSTALL A ROUTER"), ("list_price", 150.25m),
                ("active_ind", "Y"), ("num_of_trips", (short)2), ("etc", 1.5m), ("comments", "Call first"), ("common_ind", "N"),
                ("labor_class_cd", "IN"), ("restricted_ind", "Y"), ("last_update_userid", 7), ("last_update_dt", Updated),
                ("curr_timestamp", Version), ("tax_cd_type", "INSTALL-NO-HDW-SALE"))
            .Add("labor_type", ("labor_type_cd", "SRV"), ("labor_type_desc", "SERVICE"))
            .Add("labor_class", ("labor_class_cd", "IN"), ("labor_class_desc", "INSTALLATION"))
            .Add("tax_code_type", ("tax_cd_type", "INSTALL-NO-HDW-SALE"), ("tax_cd_type_desc", "INSTALLATION (NO HARDWARE SALE)"));
        using var context = TestModel.CreateContext();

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
    public async Task The_dropdowns_are_filled_from_their_aliases()
    {
        var dapper = new TableDapperContext()
            .Add("labor_type", ("labor_type_cd", "SRV"), ("labor_type_desc", "SERVICE"), ("active_ind", "Y"))
            .Add("labor_class", ("labor_class_cd", "IN"), ("labor_class_desc", "INSTALLATION"), ("active_ind", "Y"))
            .Add("tax_code", ("tax_cd_type", "PROFESSIONAL-SVCS"), ("tax_cd", "SP140000"), ("tax_cd_type_desc", "PROFESSIONAL SERVICES"));
        var queries = new LaborCodeQueries(dapper);

        Assert.Equal([new LaborCodeOption("SRV", "SERVICE")], await queries.GetActiveLaborTypesAsync());
        Assert.Equal([new LaborCodeOption("IN", "INSTALLATION")], await queries.GetActiveLaborClassesAsync());
        Assert.Equal([new LaborTaxCodeOption("PROFESSIONAL-SVCS", "SP140000", "PROFESSIONAL SERVICES")], await queries.GetActiveTaxCodesAsync());
        Assert.Contains("WHERE [active_ind] = 'Y'", dapper.Statements[0]);
        Assert.Contains("WHERE tc.[active_ind] = 'Y'", dapper.Statements[2]);
    }

    [Fact]
    public async Task The_rates_and_the_contract_facts_are_filled_from_their_aliases()
    {
        var dapper = new TableDapperContext()
            .Add("cc_labor_rates",
                ("day_id", 8), ("hour_id", 24), ("straight_time_rate", 335m), ("minimum_billing_hours", 4m), ("last_update_userid", 7),
                ("last_update_dt", Updated), ("curr_timestamp", Version))
            .Add("client_contract",
                ("client_id", 19), ("client_name", "AT&T SOLUTIONS"), ("contract_cd", "ATTS001"), ("contract_name", "PITNEY BOWES"), ("finalized_ind", true));
        var queries = new LaborRateQueries(dapper);

        var rate = Assert.Single(await queries.GetRatesAsync(19, "ATTS001"));
        var facts = await queries.FindContractAsync(19, "ATTS001");

        Assert.Equal((8, 24, 335m, 4m, 7, Updated), (rate.DayId, rate.HourId, rate.StraightTimeRate, rate.MinimumBillingHours, rate.LastUpdateUserId, rate.LastUpdateDt));
        Assert.Equal(Version, rate.RowVersion);
        Assert.Equal(new LaborRateContractFacts(19, "AT&T SOLUTIONS", "ATTS001", "PITNEY BOWES", true), facts);
        Assert.Contains("WHERE [client_id] = @clientId AND [contract_cd] = @contractCd ORDER BY [hour_id], [day_id]", dapper.Statements[0]);
    }

    [Fact]
    public async Task Save_changes_updates_matching_cells_inserts_missing_ones_and_refuses_changed_ones()
    {
        var dapper = new CapturingDapperContext { Scalars = new Queue<int>([1, 2, 0]) };
        var store = new LaborRateQueries(dapper);
        LaborRateCellValues[] cells = [new(1, 9, 95.5m, 2m, Version), new(2, 9, 95.5m, 2m, null), new(3, 9, 95.5m, 2m, [1])];

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => store.SaveRatesAsync(19, "ATTS001", cells, 42));

        Assert.Equal(3, dapper.Commands.Count);
        var (sql, param) = dapper.Commands[0];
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

        var copied = await new LaborRateQueries(dapper).CopyRatesAsync(19, "ATTS001", -1, "DEFAULT", 42);

        Assert.Equal(192, copied);
        var sql = Assert.Single(dapper.Commands).Sql;
        Assert.StartsWith("DECLARE @count int = (SELECT COUNT(*) FROM [dbo].[cc_labor_rates] WHERE [client_id] = @fromClientId AND [contract_cd] = @fromContractCd); IF @count > 0", sql);
        Assert.Contains("DELETE FROM [dbo].[cc_labor_rates] WHERE [client_id] = @clientId AND [contract_cd] = @contractCd;", sql);
        Assert.Contains("SELECT [day_id], [hour_id], @clientId, @contractCd, [straight_time_rate], [minimum_billing_hours], @userId, GETDATE()", sql);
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
    }
}
