using Acuative.InsideEdge.Application.Invoicing;
using Acuative.InsideEdge.Application.Invoicing.Services;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Invoicing.Queries;
using Acuative.InsideEdge.UnitTests.Application.Invoicing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The invoice tax procedures against the local copy, in a transaction that is rolled back. The invoice is an approved
/// one without sales tax, so the amount checks inside the procedures stay balanced (they would email on a variance, and
/// the local server has no Database Mail profile, so nothing could be sent anyway).
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class InvoiceTaxQueriesDatabaseTests
{
    private const string PickInvoice = """
        SELECT TOP 1 i.invoice_num
        FROM dbo.invoice i
            JOIN dbo.dw_invoice d ON d.invoice_num = i.invoice_num
        WHERE i.status_cd = 'A' AND d.sales_tax_amt = 0 AND ISNULL(d.communication_ind, 'N') = 'N'
            AND EXISTS (SELECT 1 FROM dbo.order_labor ol WHERE ol.invoice_num = i.invoice_num)
            AND EXISTS (SELECT 1 FROM dbo.dw_invoice_tkt t WHERE t.dw_invoice_id = d.dw_invoice_id)
        ORDER BY i.invoice_num DESC;
        """;

    [LocalDatabaseFact]
    public async Task The_reads_map_the_procedure_columns()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var invoice = (await db.QueryAsync<int>(PickInvoice)).Single();
        var queries = Queries(db);

        var lines = await queries.GetTaxLinesAsync(invoice);
        var rows = await db.ReadRowsAsync($"EXEC dbo.usp_inv_get_ticket_tax_code_details @invoice_num = {invoice};");

        Assert.Equal(rows.Count, lines.Count);
        Assert.All(lines, l => Assert.Equal(invoice, l.InvoiceNumber));
        Assert.Contains(lines, l => l.TicketType == "L");
        var first = rows[0];
        Assert.Equal((string?)first["site_state"] ?? "", lines[0].SiteState);
        Assert.Equal((string?)first["tax_override_type"] ?? "", lines[0].TaxOverrideType);
        Assert.Equal((decimal)first["total_charges"]!, lines[0].TotalCharges);

        var header = await queries.GetInvoiceAsync(invoice);
        Assert.Equal(invoice, header!.InvoiceNumber);
        Assert.NotNull(await queries.GetParentWarehouseAddressAsync());
        Assert.Null(await queries.GetInvoiceAsync(-1));
    }

    [LocalDatabaseFact]
    public async Task Approval_and_the_communication_flag_update_the_invoice()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var invoice = (await db.QueryAsync<int>(PickInvoice)).Single();
        var queries = Queries(db);

        await queries.UpdateStatusAsync(invoice, InvoiceTaxService.ApprovedStatus, 11005);
        await queries.SetCommunicationsIndicatorAsync(invoice, true, 11005);

        var row = (await db.ReadRowsAsync(
            "SELECT i.status_cd, i.last_update_userid, d.communication_ind FROM dbo.invoice i JOIN dbo.dw_invoice d ON d.invoice_num = i.invoice_num WHERE i.invoice_num = @invoice",
            new { invoice })).Single();
        Assert.Equal("A  ", row["status_cd"]);
        Assert.Equal(11005, row["last_update_userid"]);
        Assert.Equal("Y", row["communication_ind"]);
    }

    [LocalDatabaseFact]
    public async Task A_pretax_check_of_an_invoice_that_is_not_approved_finds_no_variance()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var invoice = (await db.QueryAsync<int>("SELECT TOP 1 invoice_num FROM dbo.invoice WHERE status_cd = 'R' ORDER BY invoice_num DESC;")).Single();

        Assert.True(await Queries(db).ValidatePretaxAsync(invoice));
    }

    [LocalDatabaseFact]
    public async Task The_avalara_engine_saves_each_tickets_taxable_amount_through_the_legacy_procedure()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var invoice = (await db.QueryAsync<int>(PickInvoice)).Single();
        var queries = Queries(db);
        var lines = await queries.GetTaxLinesAsync(invoice);
        lines = lines.Where(l => l.QuantityCompleted is not null).ToList();

        // No tax, so the invoice stays balanced; the taxable amount is the line amount plus one cent, so the write shows.
        var calculator = new FakeTaxCalculator
        {
            Answer = request => new(request.DocumentCode, true,
                request.Lines.Select(l => new Acuative.InsideEdge.Application.Interfaces.Integrations.TaxLineResult(l.LineNumber, l.TaxCode, 0m, l.Amount + 0.01m, [])).ToList(), []),
        };
        var engine = new AvalaraInvoiceTaxEngine(queries, calculator, Options.Create(new InvoiceTaxOptions()));

        Assert.True(await engine.ApplyAsync(invoice, lines, 11005));

        var laborTicket = lines.First(l => l.TicketType == "L");
        var expected = lines
            .Where(l => l.TicketType == "L" && l.TicketNumber == laborTicket.TicketNumber && l.OrderNumber == laborTicket.OrderNumber)
            .Sum(l => l.TotalCharges + 0.01m);
        var saved = (await db.ReadRowsAsync(
            "SELECT taxable_amt, sales_tax FROM dbo.order_labor WHERE order_num = @order AND ols_tkt_num = @ticket AND invoice_num = @invoice",
            new { order = laborTicket.OrderNumber, ticket = laborTicket.TicketNumber, invoice })).First();
        Assert.Equal(expected, (decimal)saved["taxable_amt"]!);
        Assert.Equal(0m, (decimal)saved["sales_tax"]!);
    }

    [Fact]
    public void The_xml_has_the_shape_the_procedures_read()
    {
        Assert.Equal(
            "<DocumentElement><AvaTaxResult><DocCode>150148</DocCode><order_num>9001</order_num><ticket_num>501</ticket_num>" +
            "<ticket_type>L</ticket_type><ava_tax>1.25</ava_tax><taxable_amt>100</taxable_amt><last_update_userid>77</last_update_userid>" +
            "</AvaTaxResult></DocumentElement>",
            InvoiceTaxQueries.SalesTaxXml([new("150148", 9001, 501, "L", 1.25m, 100m)], 77));

        Assert.Equal(
            "<DocumentElement><AvaTaxDetails><DocCode>150148</DocCode><order_num>9001</order_num><ticket_num>501</ticket_num>" +
            "<ticket_type>L</ticket_type><GST>5</GST><last_update_userid>77</last_update_userid></AvaTaxDetails></DocumentElement>",
            InvoiceTaxQueries.CanadaTaxXml([new("150148", 9001, 501, "L", 5m, null)], 77));
    }

    private static InvoiceTaxQueries Queries(LocalDatabase db) =>
        new(db.Context, db.Dapper, new UnitOfWork(db.Context, db.Dapper, new ServiceCollection().BuildServiceProvider()));
}
