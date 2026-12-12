using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;

namespace Acuative.InsideEdge.UnitTests.Application.Utilities;

/// <summary>Legacy Invoice\UtilExportInvoices.cs: Export runs the Epicor export procedures with the "Export All Invoices" flag.</summary>
public sealed class ExportInvoicesServiceTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Export_passes_the_export_all_flag_and_returns_the_legacy_message(bool exportAll)
    {
        var store = new FakeInvoiceExportStore();

        var result = await new ExportInvoicesService(store).ExportAsync(new ExportInvoicesRequest(exportAll));

        Assert.True(result.IsSuccess);
        Assert.Equal("Invoices Exported Successfully", result.Value.Message);
        Assert.Equal([exportAll], store.Exports);
    }

    [Fact]
    public async Task Export_needs_a_request() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => new ExportInvoicesService(new FakeInvoiceExportStore()).ExportAsync(null!));
}
