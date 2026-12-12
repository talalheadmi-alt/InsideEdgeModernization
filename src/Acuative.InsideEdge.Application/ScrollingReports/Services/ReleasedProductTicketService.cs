using System.Globalization;
using System.Text;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.ScrollingReports.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Application.ScrollingReports.Services;

/// <summary>
/// Released Product Tickets (legacy ScrollingReport\ReleasedProductTickets). Retrieve lists the released and picked
/// product tickets of a warehouse. Print Picking Tickets sets every released ticket to Picked and prints a picking
/// ticket for each (legacy RptPickingTkt.rdlc); Reprint prints one ticket again without changing it; Print 5 PM Report
/// lists the tickets released but not yet shipped with their products (legacy RptAfter5PM.rdlc).
/// </summary>
public sealed class ReleasedProductTicketService(
    IReleasedProductTicketQueries queries,
    IReleasedProductTicketStore store,
    IWarehouseQueries warehouses,
    IPermissionService permissions,
    ICurrentUser currentUser,
    IOptions<ScrollingReportOptions> options,
    TimeProvider timeProvider) : IReleasedProductTicketService
{
    public const string ReleasedMode = "R";
    public const string PickedStatus = "P";
    public const string OneTicketMode = "O";
    public const string ConcurrencyCode = "scrolling_reports.data_changed";

    public Task<ScrollingReportOptionsDto> GetOptionsAsync(CancellationToken ct = default) =>
        ScrollingReportRules.OptionsAsync(
            warehouses,
            permissions,
            currentUser,
            LegacyMenus.ReleasedProductTickets,
            LegacyMenus.ReleasedProductTicketsRefreshOperation,
            ScrollingReportRules.RefreshSeconds(options.Value.ReleasedProductTicketsRefreshSeconds),
            ct);

    public async Task<Result<ScrollingReportRows<ReleasedProductTicketDto>>> GetAsync(int? warehouseId, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var warehouse = ScrollingReportRules.Warehouse(warehouseId, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var rows = await queries.GetTicketsAsync(warehouse!.Value, ct);
        return new ScrollingReportRows<ReleasedProductTicketDto>(timeProvider.GetLocalNow().DateTime, [.. rows.Select(ToDto)]);
    }

    public async Task<Result<IReadOnlyList<PickingTicketDto>>> PrintPickingTicketsAsync(PrintPickingTicketsRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var errors = new FieldErrors();
        var warehouse = ScrollingReportRules.Warehouse(request.WarehouseId, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var tickets = await queries.GetPickingTicketsAsync(warehouse!.Value, 0, ReleasedMode, ct);
        if (tickets.Count == 0)
        {
            return Array.Empty<PickingTicketDto>();
        }

        var ticketNumbers = tickets.Select(ticket => ticket.OpsTicketNumber).Distinct().ToList();
        var products = await queries.GetPickingProductsAsync(warehouse.Value, ticketNumbers, ReleasedMode, ct);
        if (!await store.MarkPickedAsync(ticketNumbers, userId, ct))
        {
            return Error.Conflict(ConcurrencyCode, ErrorMessages.ScrollingDataChanged);
        }

        return Result<IReadOnlyList<PickingTicketDto>>.Success(await BuildPickingTicketsAsync(warehouse.Value, tickets, products, ct));
    }

    public async Task<Result<IReadOnlyList<PickingTicketDto>>> ReprintAsync(int? warehouseId, int ticketNumber, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var warehouse = ScrollingReportRules.Warehouse(warehouseId, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var tickets = await queries.GetPickingTicketsAsync(warehouse!.Value, ticketNumber, OneTicketMode, ct);
        if (tickets.Count == 0)
        {
            return Array.Empty<PickingTicketDto>();
        }

        // Legacy Reprint reads the products with the ticket's current status as the mode.
        var mode = tickets[0].StatusCode?.Trim() ?? ReleasedMode;
        var products = await queries.GetPickingProductsAsync(warehouse.Value, [ticketNumber], mode, ct);
        return Result<IReadOnlyList<PickingTicketDto>>.Success(await BuildPickingTicketsAsync(warehouse.Value, tickets, products, ct));
    }

    public async Task<Result<IReadOnlyList<After5PmTicketDto>>> GetAfter5PmReportAsync(int? warehouseId, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var warehouse = ScrollingReportRules.Warehouse(warehouseId, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var tickets = await queries.GetAfter5PmTicketsAsync(warehouse!.Value, ct);
        if (tickets.Count == 0)
        {
            return Array.Empty<After5PmTicketDto>();
        }

        var products = await queries.GetAfter5PmProductsAsync([.. tickets.Select(ticket => ticket.OpsTicketNumber).Distinct()], ct);
        var byTicket = products.ToLookup(product => product.OpsTicketNumber);
        return tickets.Select(ticket => ToDto(ticket, byTicket[ticket.OpsTicketNumber])).ToList();
    }

    internal static ReleasedProductTicketDto ToDto(ReleasedProductTicketRow row) =>
        new(
            row.OrderNumber,
            row.OpsTicketNumber,
            row.StatusDescription,
            ScrollingReportRules.YesNo(row.StagingIndicator),
            row.SitePhoneNumber,
            row.PhoneMask,
            row.ContractName,
            row.SiteName,
            row.CityState,
            row.ShipDescription,
            row.EnteredDate,
            ScrollingReportRules.LegacyDate(row.DueDate),
            ScrollingReportRules.Is(row.EscalationIndicator, "E"));

    private async Task<IReadOnlyList<PickingTicketDto>> BuildPickingTicketsAsync(
        int warehouseId,
        IReadOnlyList<PickingTicketRow> tickets,
        PickingProducts products,
        CancellationToken ct)
    {
        var productIds = products.Products.Select(product => product.ProductId).Distinct(StringComparer.Ordinal).ToList();
        var bins = productIds.Count == 0 ? [] : await queries.GetBinLocationsAsync(warehouseId, productIds, ct);
        var warehouseName = (await warehouses.GetParentWarehousesAsync(ct)).FirstOrDefault(w => w.WhseId == warehouseId)?.WhseDesc;
        var printedAt = timeProvider.GetLocalNow().DateTime;
        return [.. tickets.Select(ticket => ToPickingTicket(ticket, products, bins, warehouseName, printedAt))];
    }

    internal static PickingTicketDto ToPickingTicket(
        PickingTicketRow ticket,
        PickingProducts products,
        IReadOnlyList<BinLocationRow> bins,
        string? warehouseName,
        DateTime printedAt)
    {
        var staged = ScrollingReportRules.Is(ticket.StagingIndicator, "Y");
        var hideLocation = staged && ScrollingReportRules.Is(ticket.StagingStatusCode, "S");
        var lines = products.Products
            .Where(product => product.OpsTicketNumber == ticket.OpsTicketNumber)
            .Select(product => ToLine(product, products, bins, hideLocation))
            .ToList();

        return new PickingTicketDto(
            ticket.OpsTicketNumber,
            ticket.OrderNumber,
            printedAt,
            ticket.DueDate,
            ticket.SiteCode,
            ticket.ReferenceNumber,
            ticket.StoreNumber,
            ticket.PoNumber,
            $"{ticket.CsmFirstName?.Trim()} {ticket.CsmLastName?.Trim()}".Trim(),
            ScrollingReportRules.Is(ticket.OrderTypeName, "Client"),
            ticket.ClientName,
            ticket.ContractName,
            CustomerCaption(ticket.OrderTypeName),
            new PickingTicketAddress(
                ticket.CustomerName,
                ticket.ClientAddress1,
                ticket.ClientAddress2,
                ticket.ClientCity,
                ticket.ClientState,
                ticket.ClientZip,
                ticket.BillToAttention,
                ticket.ClientPhoneNumber,
                ticket.ClientPhoneMask),
            new PickingTicketAddress(
                ticket.ShipToName,
                ticket.ShipToAddress1,
                ticket.ShipToAddress2,
                ticket.ShipToCity,
                ticket.ShipToState,
                ticket.ShipToZip,
                ticket.ShipToContact,
                ticket.ShipPhoneNumber,
                ticket.ShipPhoneMask),
            $"{ticket.ShipDescription?.Trim()} FROM {warehouseName?.Trim()}",
            ticket.Comments,
            staged ? StagingNote(ticket.StagingStatusCode) : null,
            lines);
    }

    /// <summary>Legacy RptPickingTkt: Vendor, Tech and Client orders caption the customer block; others show nothing.</summary>
    internal static string? CustomerCaption(string? orderTypeName) => orderTypeName?.Trim() switch
    {
        "Vendor" => "Vendor:",
        "Tech" => "Employee:",
        "Client" => "Customer:",
        _ => null,
    };

    internal static string? StagingNote(string? stagingStatusCode) => stagingStatusCode?.Trim() switch
    {
        "O" => " THIS EQUIPMENT IS TO BE STAGED. PLEASE BRING TO THE TEST ROOM.",
        "R" => " THIS TICKET IS BEING PICKED! ",
        "S" => " STAGING COMPLETE. PLEASE RETRIEVE EQUIPMENT FROM THE STAGED RACK.",
        _ => null,
    };

    private static PickingTicketLineDto ToLine(PickingProductRow product, PickingProducts products, IReadOnlyList<BinLocationRow> bins, bool hideLocation)
    {
        var acuativeOwned = ScrollingReportRules.Is(product.ClientOwnedIndicator, "N");
        var contract = product.ClientContractNumber?.Trim() ?? string.Empty;
        return new PickingTicketLineDto(
            product.ProductId,
            product.ProductDescription,
            acuativeOwned ? "Acuative" : $"{product.ClientId}  {contract}",
            product.TypeIndicator?.Trim() is "GS" or "GN" or "GR" ? "Good" : "Bad",
            product.QuantityOrdered,
            ScrollingReportRules.YesNo(product.SerialIndicator),
            product.QuantityOnHand,
            product.TypeIndicator,
            hideLocation ? null : Location(product, bins, acuativeOwned ? 0 : product.ClientId ?? 0, acuativeOwned ? "0" : contract),
            Serials(product, products.Serials),
            Comments(product, products.Comments));
    }

    /// <summary>Legacy TicketComponent: an "Assign SN:" line per serial on the ticket, then blank lines up to the quantity for a serialized product.</summary>
    internal static string? Serials(PickingProductRow product, IReadOnlyList<PickingSerialRow> serials)
    {
        var text = new StringBuilder();
        var assigned = 0;
        foreach (var serial in serials.Where(serial =>
            serial.OpsTicketNumber == product.OpsTicketNumber
            && serial.ProductId == product.ProductId
            && serial.ManufacturerId == product.ManufacturerId
            && serial.TypeIndicator == product.TypeIndicator
            && serial.ClientOwnedIndicator == product.ClientOwnedIndicator))
        {
            assigned++;
            text.Append("Assign SN: ").Append(serial.SerialNumber).Append('\n');
        }

        if (ScrollingReportRules.Is(product.SerialIndicator, "Y"))
        {
            for (var i = 0; i < product.QuantityOrdered - assigned; i++)
            {
                text.Append("SN:____________________\n");
            }
        }

        return text.Length == 0 ? null : text.ToString();
    }

    /// <summary>Legacy TicketComponent: "{comment date} : {comment}" per PROD-PCK comment of the product.</summary>
    internal static string? Comments(PickingProductRow product, IReadOnlyList<PickingCommentRow> comments)
    {
        var text = new StringBuilder();
        foreach (var comment in comments.Where(comment => comment.ProductId == product.ProductId && comment.ManufacturerId == product.ManufacturerId))
        {
            text.Append(comment.CommentDate?.ToString("M/d/yyyy h:mm:ss tt", CultureInfo.InvariantCulture))
                .Append(" : ")
                .Append(comment.Comments)
                .Append('\n');
        }

        return text.Length == 0 ? null : text.ToString();
    }

    /// <summary>Legacy ReleasedProductTickets: "Location: " then " rack upright shelf" for each bin of the product, owner and contract.</summary>
    internal static string Location(PickingProductRow product, IReadOnlyList<BinLocationRow> bins, int clientId, string contractCode)
    {
        var text = new StringBuilder("Location: ");
        foreach (var bin in bins.Where(bin =>
            bin.ProductId == product.ProductId
            && bin.ManufacturerId == product.ManufacturerId
            && bin.ClientId == clientId
            && bin.ContractCode == contractCode))
        {
            text.Append(' ').Append(bin.Rack).Append(bin.Upright).Append(bin.Shelf);
        }

        return text.ToString();
    }

    internal static After5PmTicketDto ToDto(After5PmTicketRow ticket, IEnumerable<After5PmProductRow> products) =>
        new(
            ticket.OpsTicketNumber,
            ticket.OrderNumber,
            ticket.DueDate,
            ticket.StatusDescription,
            ticket.OrderType?.Trim() switch
            {
                "C" => "Client/Contract",
                "V" => "VendorId VendorName",
                _ => "TechId TechName",
            },
            $"{ticket.CustomerId} - {ticket.ClientContractNumber?.Trim()} : {ticket.CustomerName?.Trim()}",
            ticket.EmployeeName,
            $"Ship Via: {ticket.ShipDescription?.Trim()}",
            ticket.Comments,
            ScrollingReportRules.Is(ticket.StagingStatusCode, "S"),
            [.. products.Select(product => new After5PmProductDto(product.ProductId, product.ManufacturerName, product.ProductDescription, product.QuantityOrdered))]);
}
