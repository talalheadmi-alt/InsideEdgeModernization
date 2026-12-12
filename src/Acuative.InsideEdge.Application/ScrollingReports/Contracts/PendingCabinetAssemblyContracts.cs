namespace Acuative.InsideEdge.Application.ScrollingReports.Contracts;

/// <summary>The legacy search criteria: a warehouse (required), and optionally a client and one of its contracts.</summary>
public sealed record PendingCabinetAssemblySearch(int? WarehouseId, int? ClientId, string? ContractCode);

/// <summary>One row of the Pending Cabinet Assemblies grid (legacy SR_PendingCabinetAssemblies.sql).</summary>
public sealed record PendingCabinetAssemblyDto(
    string MaterialId,
    string Description,
    string? ProductionOrderNumber,
    DateTime? StartDate,
    string Inventoried,
    string? MissingBackOrder,
    int OrderNumber,
    int ProductTicketNumber,
    string? ClientContract,
    string SiteName,
    string? CityStateCountry);

/// <summary>A contract of the entered client (legacy Contract Cd combo: Contract Cd, Contract Name, Client Id, Client Name).</summary>
public sealed record CabinetContractOption(string ContractCode, string? ContractName, int ClientId, string ClientName);

/// <summary>One product of the product ticket (legacy View Products dialog). Serials lists its serial numbers.</summary>
public sealed record CabinetProductDto(string ProductId, string? Manufacturer, string Owner, string? ProductType, int Ordered, string? Serials);
