namespace Acuative.InsideEdge.Application.ScrollingReports.Contracts;

/// <summary>
/// One row of the Released Product Tickets grid (usp_ReleasedProdtTkt_Get_ReleasedProdtTktDetails). Stage is "Yes"
/// (red) or "No"; SitePhone is shown with PhoneMask (the site country's mask); Escalated marks a red row.
/// </summary>
public sealed record ReleasedProductTicketDto(
    int OrderNumber,
    int TicketNumber,
    string? Status,
    string Stage,
    string? SitePhone,
    string? PhoneMask,
    string? ClientContract,
    string? SiteName,
    string? CityStateCountry,
    string? ShipVia,
    DateTime? EntryDate,
    DateTime? DueDate,
    bool Escalated);

/// <summary>Print Picking Tickets: the warehouse whose released tickets are picked.</summary>
public sealed record PrintPickingTicketsRequest(int? WarehouseId);

/// <summary>
/// One picking ticket (legacy RptPickingTkt.rdlc). CustomerCaption is "Customer:", "Vendor:" or "Employee:";
/// ShowClientContract is false unless the order is a client order; StagingNote is the legacy staging instruction.
/// Phone numbers come with the mask of their country.
/// </summary>
public sealed record PickingTicketDto(
    int TicketNumber,
    int OrderNumber,
    DateTime PrintedAt,
    DateTime? DueDate,
    string? SiteCode,
    string? ReferenceNumber,
    string? StoreNumber,
    string? PoNumber,
    string? AcuativeContact,
    bool ShowClientContract,
    string? ClientName,
    string? ContractName,
    string? CustomerCaption,
    PickingTicketAddress Customer,
    PickingTicketAddress ShipTo,
    string? ShipVia,
    string? Comments,
    string? StagingNote,
    IReadOnlyList<PickingTicketLineDto> Lines);

/// <summary>A name and address block of the picking ticket with its contact and phone.</summary>
public sealed record PickingTicketAddress(
    string? Name,
    string? Address1,
    string? Address2,
    string? City,
    string? State,
    string? Zip,
    string? Contact,
    string? Phone,
    string? PhoneMask);

/// <summary>
/// One product line of a picking ticket. Ownership is "Acuative" or "{client id}  {contract}"; Condition is Good or Bad;
/// Serials holds the "Assign SN:" and "SN:____" lines; Location is blank for staged equipment.
/// </summary>
public sealed record PickingTicketLineDto(
    string ProductId,
    string? Description,
    string Ownership,
    string Condition,
    int QuantityOrdered,
    string SerialIndicator,
    int? QuantityOnHand,
    string? TypeIndicator,
    string? Location,
    string? Serials,
    string? Comments);

/// <summary>One ticket of the 5:00 PM Report (released but not yet shipped) with its products.</summary>
public sealed record After5PmTicketDto(
    int TicketNumber,
    int OrderNumber,
    DateTime? DueDate,
    string? Status,
    string CustomerCaption,
    string Customer,
    string? OperationsContact,
    string ShipVia,
    string? Comments,
    bool InStaging,
    IReadOnlyList<After5PmProductDto> Products);

public sealed record After5PmProductDto(string ProductId, string? Manufacturer, string? Description, int QuantityOrdered);
