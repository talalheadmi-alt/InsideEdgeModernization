namespace Acuative.InsideEdge.Application.ScrollingReports.Persistence;

/// <summary>A row of usp_ReleasedProdtTkt_Get_ReleasedProdtTktDetails (due_dt is CONVERT(..., 101) text).</summary>
public sealed record ReleasedProductTicketRow(
    int OrderNumber,
    int OpsTicketNumber,
    string? SitePhoneNumber,
    string? ContractName,
    string? SiteName,
    string? CityState,
    string? StatusDescription,
    string? ShipDescription,
    DateTime? EnteredDate,
    string? DueDate,
    string? StagingIndicator,
    string? EscalationIndicator,
    string? PhoneMask);

/// <summary>A ticket of usp_ReleasedProdtTkt_Get_RptReleasedProdtTktDetail (the picking ticket header).</summary>
public sealed record PickingTicketRow(
    int OpsTicketNumber,
    int OrderNumber,
    string? StatusCode,
    DateTime? DueDate,
    string? OrderTypeName,
    string? ClientName,
    string? ContractName,
    string? CustomerName,
    string? ClientAddress1,
    string? ClientAddress2,
    string? ClientCity,
    string? ClientState,
    string? ClientZip,
    string? ClientPhoneNumber,
    string? ClientPhoneMask,
    string? BillToAttention,
    string? ShipToName,
    string? ShipToAddress1,
    string? ShipToAddress2,
    string? ShipToCity,
    string? ShipToState,
    string? ShipToZip,
    string? ShipToContact,
    string? ShipPhoneNumber,
    string? ShipPhoneMask,
    string? ShipDescription,
    string? StagingIndicator,
    string? StagingStatusCode,
    string? StoreNumber,
    string? SiteCode,
    string? ReferenceNumber,
    string? PoNumber,
    string? CsmFirstName,
    string? CsmLastName,
    string? Comments);

/// <summary>A product of usp_ReleasedProdtTkt_Get_RptOpsTktNumProdtTktDetail (first result set).</summary>
public sealed record PickingProductRow(
    int OpsTicketNumber,
    string ProductId,
    int ManufacturerId,
    string? ProductDescription,
    string? ClientOwnedIndicator,
    int? ClientId,
    string? ClientContractNumber,
    string? TypeIndicator,
    int QuantityOrdered,
    string? SerialIndicator,
    int? QuantityOnHand);

/// <summary>A PROD-PCK product comment (second result set).</summary>
public sealed record PickingCommentRow(string ProductId, int ManufacturerId, string? Comments, DateTime? CommentDate);

/// <summary>A serial number already on the product ticket (third result set).</summary>
public sealed record PickingSerialRow(int OpsTicketNumber, string ProductId, int ManufacturerId, string? TypeIndicator, string? ClientOwnedIndicator, string? SerialNumber);

/// <summary>The three result sets of usp_ReleasedProdtTkt_Get_RptOpsTktNumProdtTktDetail.</summary>
public sealed record PickingProducts(IReadOnlyList<PickingProductRow> Products, IReadOnlyList<PickingCommentRow> Comments, IReadOnlyList<PickingSerialRow> Serials);

/// <summary>A bin of usp_Receiving_Rpt_ProdWhseBinDetails (client 0 and contract "" when not set).</summary>
public sealed record BinLocationRow(string ProductId, int ManufacturerId, int ClientId, string ContractCode, string? Rack, int Upright, string? Shelf);

/// <summary>A ticket of usp_ReleasedProdtTkt_Get_RptAfter5PMDetails.</summary>
public sealed record After5PmTicketRow(
    int OpsTicketNumber,
    int OrderNumber,
    DateTime? DueDate,
    string? StagingStatusCode,
    string? StatusDescription,
    int? CustomerId,
    string? ClientContractNumber,
    string? CustomerName,
    string? EmployeeName,
    string? ShipDescription,
    string? Comments,
    string? OrderType);

/// <summary>A product of usp_ReleasedProdtTkt_Get_RptAfter5PMProdtDetails.</summary>
public sealed record After5PmProductRow(int OpsTicketNumber, string ProductId, string? ManufacturerName, string? ProductDescription, int QuantityOrdered);

/// <summary>Reads of the Released Product Tickets screen and its reports (legacy TicketComponent and ReceivingComponent).</summary>
public interface IReleasedProductTicketQueries
{
    /// <summary>usp_ReleasedProdtTkt_Get_ReleasedProdtTktDetails: the released and picked product tickets of the warehouse.</summary>
    Task<IReadOnlyList<ReleasedProductTicketRow>> GetTicketsAsync(int warehouseId, CancellationToken ct = default);

    /// <summary>
    /// usp_ReleasedProdtTkt_Get_RptReleasedProdtTktDetail: mode 'R' with ticket 0 lists every released ticket of the
    /// warehouse; mode 'O' lists one ticket whatever its status (Reprint).
    /// </summary>
    Task<IReadOnlyList<PickingTicketRow>> GetPickingTicketsAsync(int warehouseId, int ticketNumber, string mode, CancellationToken ct = default);

    /// <summary>usp_ReleasedProdtTkt_Get_RptOpsTktNumProdtTktDetail: the products, PROD-PCK comments and serials of the tickets.</summary>
    Task<PickingProducts> GetPickingProductsAsync(int warehouseId, IReadOnlyList<int> ticketNumbers, string mode, CancellationToken ct = default);

    /// <summary>usp_Receiving_Rpt_ProdWhseBinDetails: the warehouse bins of the products (legacy list "id1,id2,").</summary>
    Task<IReadOnlyList<BinLocationRow>> GetBinLocationsAsync(int warehouseId, IReadOnlyList<string> productIds, CancellationToken ct = default);

    /// <summary>usp_ReleasedProdtTkt_Get_RptAfter5PMDetails: released and picked tickets of the warehouse not on hold.</summary>
    Task<IReadOnlyList<After5PmTicketRow>> GetAfter5PmTicketsAsync(int warehouseId, CancellationToken ct = default);

    /// <summary>usp_ReleasedProdtTkt_Get_RptAfter5PMProdtDetails: the products of the tickets.</summary>
    Task<IReadOnlyList<After5PmProductRow>> GetAfter5PmProductsAsync(IReadOnlyList<int> ticketNumbers, CancellationToken ct = default);
}

/// <summary>Write of the Released Product Tickets screen.</summary>
public interface IReleasedProductTicketStore
{
    /// <summary>
    /// usp_releasedprodttkt_u_order_product @status_cd 'P': sets the released tickets to Picked and logs order_prod_chg.
    /// False, with nothing changed, when one of them is no longer released (the procedure raises 50010).
    /// </summary>
    Task<bool> MarkPickedAsync(IReadOnlyList<int> ticketNumbers, int userId, CancellationToken ct = default);
}
