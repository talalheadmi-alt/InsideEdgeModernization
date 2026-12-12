using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Acuative.InsideEdge.Application.Common.Validation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

/// <summary>
/// One client shipping markup (dbo.cc_ship_method). The key is (clientId, contractCd, shipCd); contractCd is null when the
/// markup is for every contract of the client. [NotMapped] properties are display values filled by the read repository.
/// </summary>
public sealed class CcShipMethodDto
{
    public int ClientId { get; set; }

    public string? ContractCd { get; set; }

    public string ShipCd { get; set; } = string.Empty;

    public decimal MarkupPct { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public byte[] RowVersion { get; set; } = [];

    [NotMapped]
    public string? ClientName { get; set; }

    [NotMapped]
    public string? ContractName { get; set; }

    /// <summary>ship_method.ship_desc of <see cref="ShipCd"/>.</summary>
    [NotMapped]
    public string? ShipDesc { get; set; }

    /// <summary>ship_method.carrier_cd of <see cref="ShipCd"/>.</summary>
    [NotMapped]
    public string? CarrierCd { get; set; }

    [NotMapped]
    public string? LastUpdateUserName { get; set; }
}

/// <summary>New client shipping markup. Client, shipping code and markup are required; the contract is optional.</summary>
public sealed class CreateCcShipMethodRequest
{
    [Required]
    public int? ClientId { get; set; }

    [StringLength(18)]
    public string? ContractCd { get; set; }

    [Required, StringLength(3)]
    public string? ShipCd { get; set; }

    [Required, DecimalPrecision(5, 2)]
    public decimal? MarkupPct { get; set; }
}

/// <summary>Changes to a client shipping markup: only the markup (the key columns were read-only in the legacy grid).</summary>
public sealed class UpdateCcShipMethodRequest
{
    [Required, DecimalPrecision(5, 2)]
    public decimal? MarkupPct { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}

/// <summary>An active client (legacy SQL_CLIENT_ID).</summary>
public sealed record ShipMarkupClientOption(int ClientId, string ClientName);

/// <summary>A contract of an active client (legacy SQL_CONTRACT_NAME: Contract_CD, ClientID, Client Name, Contract Name).</summary>
public sealed record ShipMarkupContractOption(int ClientId, string ClientName, string ContractCd, string? ContractName);

/// <summary>A shipping method (legacy SQL_ALL_SHIP_TO_CODE: "Shipping Cd", "Shipping Description").</summary>
public sealed record ShipMarkupMethodOption(string ShipCd, string ShipDesc, string? CarrierCd, string ActiveInd);
