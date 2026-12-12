using System.Globalization;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Rows;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.ScrollingReports;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The LINQ port of the legacy TicketSql\SR_PendingCabinetAssemblies.sql against the legacy statement itself, on the
/// local database. The local copy holds no pending cabinet, so the test first makes some (in its rolled-back
/// transaction): EFI install tickets of two warehouses are reopened, their labor tickets put on hold, their products
/// made cabinets, some put on hold with a missing reason and some staged.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class PendingCabinetAssemblyQueriesDatabaseTests
{
    /// <summary>SR_PendingCabinetAssemblies.sql as the legacy screen runs it (comments removed).</summary>
    private const string LegacySql = """
        SELECT ops.product_id, p.product_desc, opss.serial_num, op.due_dt,
            inventoried = CASE WHEN op.staging_ind = 'Y' AND op.staging_status_cd = 'S' AND op.staging_dt IS NOT NULL THEN 'YES' ELSE 'NO' END,
            missing_bo = CASE WHEN op.hold_ind = 'Y' AND op_chg2.reason_cd in ('18','21','22','30','31','32','33','237','238','249','252','259','282') THEN 'YES' ELSE NULL END,
            o.order_num, op.ops_tkt_num,
            contract_name = dbo.f_concat(dbo.f_concat(cc.client_id, ': ', cc.contract_cd), ' - ', cc.contract_name),
            o.site_name,
            site_city = dbo.f_concat(dbo.f_concat(o.site_city, ', ', o.site_state), ', ', o.site_country)
        FROM order_product op
        INNER JOIN orders o ON o.order_num = op.order_num
        INNER JOIN order_prod_seg ops ON op.ops_tkt_num = ops.ops_tkt_num
        INNER JOIN product p ON p.product_id = ops.product_id AND p.manuf_id = ops.manuf_id
        INNER JOIN order_labor ol ON ol.ols_tkt_num = op.ols_tkt_num
        INNER JOIN order_labor_seg ols ON ols.ols_tkt_num = ol.ols_tkt_num
        LEFT OUTER JOIN order_prod_seg_ser opss ON ops.product_id = opss.product_id AND ops.ops_tkt_num = opss.ops_tkt_num
            AND ops.manuf_id = opss.manuf_id AND ops.client_owned_ind = opss.client_owned_ind
            AND ops.rental_years = opss.rental_years AND ops.prod_type_cd = opss.prod_type_cd
        LEFT OUTER JOIN client_contract cc ON o.client_id = cc.client_id AND o.contract_cd = cc.contract_cd
        LEFT OUTER JOIN (SELECT ops_tkt_num, last_changed_dt = MAX(last_changed_dt) FROM order_prod_chg WHERE reason_cd_type = 'H' GROUP BY ops_tkt_num) AS op_chg
            ON op.ops_tkt_num = op_chg.ops_tkt_num
        LEFT OUTER JOIN order_prod_chg AS op_chg2 ON op_chg.ops_tkt_num = op_chg2.ops_tkt_num AND op_chg.last_changed_dt = op_chg2.last_changed_dt
        LEFT OUTER JOIN (SELECT receiving_num = MAX(r.receiving_num), r.whse_id, rs.client_id, rs.contract_cd, rs.product_id, rs.manuf_id, rss.serial_num
                FROM receiving AS r
                INNER JOIN recv_seg AS rs ON rs.receiving_num = r.receiving_num
                LEFT OUTER JOIN recv_seg_ser AS rss ON rs.receiving_num = rss.receiving_num AND rs.product_id = rss.product_id
                    AND rs.manuf_id = rss.manuf_id AND rs.client_owned_ind = rss.client_owned_ind AND rs.line_item_num = rss.line_item_num
                GROUP BY r.whse_id, rs.client_id, rs.contract_cd, rs.product_id, rs.manuf_id, rss.serial_num) rcvMax
            ON ops.client_id = IsNull(rcvMax.client_id, 0) AND ops.contract_cd = IsNull(rcvMax.contract_cd, '0')
            AND op.whse_id = rcvMax.whse_id AND p.product_id = rcvMax.product_id AND p.manuf_id = rcvMax.manuf_id
            AND (p.serial_ind = 'N' OR opss.serial_num = rcvMax.serial_num)
        LEFT OUTER JOIN receiving ON rcvMax.receiving_num = receiving.receiving_num
        WHERE op.status_cd NOT IN ('C', 'X') AND p.prod_class_cd = 'CAB' AND ols.labor_cd = 'T-EFI-INSTALL' AND ol.status_cd = 'H'
            AND op.whse_id = @whse_id AND (@client_id = 0 OR o.client_id = @client_id) AND (@contract_cd = '' OR o.contract_cd = @contract_cd)
        ORDER BY op.due_dt asc, receiving.received_dt asc
        """;

    /// <summary>Makes pending cabinets of the EFI install tickets of warehouses 6668 and 7240 (rolled back with the test).</summary>
    private const string Fixture = """
        DECLARE @t TABLE (ops int PRIMARY KEY, ols int, n int);
        INSERT @t SELECT ops, ols, ROW_NUMBER() OVER (ORDER BY ops) FROM (
            SELECT TOP (30) op.ops_tkt_num ops, op.ols_tkt_num ols FROM order_product op
                JOIN order_labor_seg s ON s.ols_tkt_num = op.ols_tkt_num AND s.labor_cd = 'T-EFI-INSTALL' WHERE op.whse_id = 6668 ORDER BY op.ops_tkt_num DESC
            UNION ALL
            SELECT TOP (10) op.ops_tkt_num, op.ols_tkt_num FROM order_product op
                JOIN order_labor_seg s ON s.ols_tkt_num = op.ols_tkt_num AND s.labor_cd = 'T-EFI-INSTALL' WHERE op.whse_id = 7240 ORDER BY op.ops_tkt_num DESC) x;
        UPDATE op SET status_cd = 'R',
            hold_ind = CASE WHEN t.n % 3 = 0 THEN 'Y' ELSE 'N' END,
            staging_ind = CASE WHEN t.n % 4 = 0 THEN 'Y' ELSE op.staging_ind END,
            staging_status_cd = CASE WHEN t.n % 4 = 0 THEN 'S' ELSE op.staging_status_cd END,
            staging_dt = CASE WHEN t.n % 4 = 0 THEN op.entered_dt WHEN t.n % 8 = 2 THEN NULL ELSE op.staging_dt END
            FROM order_product op JOIN @t t ON t.ops = op.ops_tkt_num;
        UPDATE ol SET status_cd = 'H' FROM order_labor ol WHERE ol.ols_tkt_num IN (SELECT ols FROM @t);
        UPDATE p SET prod_class_cd = 'CAB' FROM product p
            WHERE EXISTS (SELECT 1 FROM order_prod_seg s JOIN @t t ON t.ops = s.ops_tkt_num WHERE s.product_id = p.product_id AND s.manuf_id = p.manuf_id);
        UPDATE c SET reason_cd_type = 'H', reason_cd = CASE WHEN t.n % 2 = 0 THEN '18' ELSE '99' END
            FROM order_prod_chg c JOIN @t t ON t.ops = c.ops_tkt_num
            WHERE c.last_changed_dt = (SELECT MAX(c2.last_changed_dt) FROM order_prod_chg c2 WHERE c2.ops_tkt_num = c.ops_tkt_num);
        """;

    public static TheoryData<int, int, string> Searches => new()
    {
        { 6668, 0, "" },
        { 7240, 0, "" },
        { 6668, 5021, "" },
        { 6668, 5021, "VAV001" },
        { 6668, 5086, "SONU001" },
        { 6668, 5086, "VAV001" },
        { 6668, 999999, "" },
        { 1, 0, "" },
    };

    [LocalDatabaseFact]
    public async Task Search_returns_the_rows_of_the_legacy_statement()
    {
        await using var db = await LocalDatabase.OpenAsync();
        await db.ExecuteAsync(Fixture);
        var queries = new PendingCabinetAssemblyQueries(db.Context, db.Dapper);
        var total = 0;

        foreach (var (warehouse, client, contract) in Searches.Select(row => ((int)row[0], (int)row[1], (string)row[2])))
        {
            var legacy = (await db.QueryAsync<dynamic>(LegacySql, new { whse_id = warehouse, client_id = client, contract_cd = contract }))
                .Select(item => FromLegacy(LegacyRow.Of((object)item)))
                .ToList();
            var ported = await queries.SearchAsync(warehouse, client, contract);
            var scenario = $"{warehouse}/{client}/{contract}";

            Assert.True(legacy.Count == ported.Count, $"{scenario}: {legacy.Count} legacy rows, {ported.Count} ported rows");
            Assert.Equal(legacy.Select(Describe).Order(StringComparer.Ordinal), ported.Select(Describe).Order(StringComparer.Ordinal));
            Assert.Equal(legacy.Select(row => row.StartDate), ported.Select(row => row.StartDate));
            total += ported.Count;
        }

        Assert.True(total > 0, "The fixture made no pending cabinet.");
    }

    private static PendingCabinetAssemblyDto FromLegacy(IDictionary<string, object> row) =>
        new(
            LegacyRow.Text(row, "product_id")!,
            LegacyRow.Text(row, "product_desc")!,
            LegacyRow.Text(row, "serial_num"),
            LegacyRow.Date(row, "due_dt"),
            LegacyRow.Text(row, "inventoried")!,
            LegacyRow.Text(row, "missing_bo"),
            LegacyRow.Int(row, "order_num"),
            LegacyRow.Int(row, "ops_tkt_num"),
            LegacyRow.Text(row, "contract_name"),
            LegacyRow.Text(row, "site_name")!,
            LegacyRow.Text(row, "site_city"));

    private static string Describe(PendingCabinetAssemblyDto row) =>
        string.Join(
            "|",
            row.MaterialId.TrimEnd(),
            row.Description.TrimEnd(),
            row.ProductionOrderNumber,
            row.StartDate?.ToString("O", CultureInfo.InvariantCulture),
            row.Inventoried,
            row.MissingBackOrder,
            row.OrderNumber,
            row.ProductTicketNumber,
            row.ClientContract,
            row.SiteName.TrimEnd(),
            row.CityStateCountry);
}
