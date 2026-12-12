using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Utilities.Queries;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every command of the Utilities screens (LINQ reads and stored-procedure calls), checked against
/// Baselines/{QueryClass}.sql.txt, one baseline per query class.
/// </summary>
public sealed class UtilitiesQueriesSqlTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 1, 2, 3];

    [Fact]
    public async Task Invoice_export_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("InvoiceExportQueries");

        await baseline.RunAsync("export new invoices", d => new InvoiceExportQueries(d).ExportAsync(false));
        await baseline.RunAsync("export all invoices", d => new InvoiceExportQueries(d).ExportAsync(true));

        baseline.Verify();
    }

    [Fact]
    public async Task Labor_comment_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("LaborCommentQueries");

        await baseline.RunAsync("statuses", (d, c) => new LaborCommentQueries(c, d).GetStatusesAsync());
        await baseline.RunAsync("service types", (d, c) => new LaborCommentQueries(c, d).GetServiceTypesAsync(15, "C-15"));
        await baseline.RunAsync("tickets: all service types, all statuses", (d, c) => new LaborCommentQueries(c, d).GetTicketsAsync(15, "C-15", "ALL", "ALL", "CUSTOMER"));
        await baseline.RunAsync("tickets: one service type and status", (d, c) => new LaborCommentQueries(c, d).GetTicketsAsync(15, "C-15", "INS", "OPN", "INTERNAL"));
        await baseline.RunAsync("comment update", (d, c) => new LaborCommentQueries(c, d).UpdateCommentAsync(7001, Version, "CUSTOMER", "Replaced the switch.", 99), 1);

        baseline.Verify();
    }

    [Fact]
    public async Task Payroll_export_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("PayrollExportQueries");
        var payrollDate = new DateTime(2026, 6, 12);

        await baseline.RunAsync("periods: every year", (d, c) => new PayrollExportQueries(c, d).GetPeriodsAsync(null));
        await baseline.RunAsync("periods: one year", (d, c) => new PayrollExportQueries(c, d).GetPeriodsAsync(2026));
        await baseline.RunAsync("locked", (d, c) => new PayrollExportQueries(c, d).GetLockedAsync(payrollDate));
        await baseline.RunAsync("not locked", (d, c) => new PayrollExportQueries(c, d).GetNotLockedAsync(payrollDate));

        baseline.Verify();
    }

    [Fact]
    public async Task Sales_commission_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("SalesCommissionQueries");
        var values = new CommissionValues(15, 2026, 6, 120000m, 100000m, 25000m, 5000m, 1450.5m, 3000m, 2000m, 90000m);

        await baseline.RunAsync("employee", (d, c) => Commission(c, d).FindEmployeeAsync(15));
        await baseline.RunAsync("first open period", (d, c) => Commission(c, d).GetFirstOpenPeriodAsync());
        await baseline.RunAsync("summaries: every employee", (d, c) => Commission(c, d).GetSummariesAsync(0, 2026, 6), Summary);
        await baseline.RunAsync("summaries: one employee", (d, c) => Commission(c, d).GetSummariesAsync(15, 2026, 6), Summary);
        await baseline.RunAsync("quota amount", (d, c) => Commission(c, d).GetQuotaAmountAsync(15, new DateTime(2026, 6, 1)));
        await baseline.RunAsync(
            "earned before",
            (d, c) => Commission(c, d).GetEarnedBeforeAsync(15, 2026, 6),
            SqlBaseline.Rows(new { value = 1200m }),
            SqlBaseline.Rows(new { value = 450000m }));
        await baseline.RunAsync("credits", (d, c) => Commission(c, d).GetCreditsAsync(15, 2026, 6));
        await baseline.RunAsync(
            "product margin retirement",
            (d, c) => Commission(c, d).GetProductMarginRetirementAsync(0.25m),
            Margin(0.1m, 0.5m),
            Margin(0.4m, 1.5m),
            SqlBaseline.Rows(new { value = 1m }));
        await baseline.RunAsync("product margin retirement: no margins", (d, c) => Commission(c, d).GetProductMarginRetirementAsync(0.25m));
        await baseline.RunAsync("quota percentages", (d, c) => Commission(c, d).GetQuotaPercentagesAsync(15));
        await baseline.RunAsync("save", (d, c) => Commission(c, d).SaveAsync(values, 99));
        await baseline.RunAsync("commission", (d, c) => Commission(c, d).GetCommissionAsync(15, 2026, 1, 6));

        baseline.Verify();
    }

    [Fact]
    public async Task Site_utility_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("SiteUtilityQueries");
        var row = new SiteUtilityRowDto
        {
            SiteId = 501, SiteName = "Main & Co <HQ>", Address1 = "1 Main St", City = "Dallas", State = "TX", Zip = "75201",
            Country = "USA", Zone = 3, DispatchZone = 4, StoreNumber = "S-12", Nickname = "HQ",
        };

        await baseline.RunAsync("sites", (d, c) => new SiteUtilityQueries(c, d).GetSitesAsync("C-15"));
        await baseline.RunAsync("site to add", (d, c) => new SiteUtilityQueries(c, d).GetSiteToAddAsync(501));
        await baseline.RunAsync("can add", (d, c) => new SiteUtilityQueries(c, d).CanAddAsync(501), SqlBaseline.Rows(new { value = true }), SqlBaseline.Rows(new { value = false }));
        await baseline.RunAsync("can add: inactive site", (d, c) => new SiteUtilityQueries(c, d).CanAddAsync(501), SqlBaseline.Rows(new { value = false }));
        await baseline.RunAsync("client site ids", (d, c) => new SiteUtilityQueries(c, d).GetClientSiteIdsAsync("C-15"));
        await baseline.RunAsync("locked site ids", (d, c) => new SiteUtilityQueries(c, d).GetLockedSiteIdsAsync([501, 502]));
        await baseline.RunAsync("zones", (d, c) => new SiteUtilityQueries(c, d).GetZonesAsync());
        await baseline.RunAsync("countries", (d, c) => new SiteUtilityQueries(c, d).GetCountriesAsync());
        await baseline.RunAsync("save", (d, c) => new SiteUtilityQueries(c, d).SaveAsync([row], 99));

        baseline.Verify();
    }

    [Fact]
    public async Task Shipment_tracking_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("ShipmentTrackingQueries");
        var from = new DateTime(2026, 5, 1);
        var to = new DateTime(2026, 5, 31);
        var delivered = new TrackingResult("794600000001", "FedEx", "Delivered", new DateTimeOffset(2026, 5, 4, 10, 15, 0, TimeSpan.FromHours(-5)), "J.SMITH", [])
        {
            StatusCode = "DL",
            CarrierCode = "FDXE",
        };
        var failed = TrackingResult.Failed("1Z999", "UPS", "151018", "Invalid tracking number");

        await baseline.RunAsync("search: FedEx by dates", d => new ShipmentTrackingQueries(d).SearchAsync("FED", from, to, 0, 0, "0", false));
        await baseline.RunAsync("search: one ticket", d => new ShipmentTrackingQueries(d).SearchAsync("", from, to, 7001, 0, "0", false));
        await baseline.RunAsync("search: automatic UPS for a client", d => new ShipmentTrackingQueries(d).SearchAsync("UPS", from, to, 0, 15, "C-15", true));
        await baseline.RunAsync("save: FedEx", d => new ShipmentTrackingQueries(d).SaveTrackingAsync("FED", 7001, "794600000001", delivered, 11005));
        await baseline.RunAsync("save: UPS error", d => new ShipmentTrackingQueries(d).SaveTrackingAsync("UPS", 7002, "1Z999", failed, 11005));

        baseline.Verify();
    }

    private static readonly DataTable Summary = SqlBaseline.Rows(new
    {
        emp_id = 15, product_invoicing = 120000m, unit_cost = 90000m, smartnet_invoicing = 3000m, smartnet_cost = 2000m,
        labor_invoicing = 25000m, mt_cont_invoicing = 5000m, rental_invoicing = 0m,
    });

    private static DataTable Margin(decimal margin, decimal retirement) =>
        SqlBaseline.Rows(new { margin_pct = margin, quota_retirement_pct = retirement });

    private static SalesCommissionQueries Commission(AppDbContext context, IDapperContext dapper) =>
        new(context, dapper, Options.Create(new DatabaseOptions()));
}
