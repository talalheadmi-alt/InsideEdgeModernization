namespace Acuative.InsideEdge.Domain.Setup.Shipping;

/// <summary>
/// dbo.cc_ship_method: the shipping markup of a client (and optionally one contract) for a shipping method
/// (legacy menu "Client Shipping Methods", generic maintenance form).
/// <para>
/// The table has no primary key in the database. The logical key is the one the legacy generic form used:
/// its UPDATE is "WHERE client_id = .. AND ISNULL(contract_cd, '') = .. AND ship_cd = .. AND curr_timestamp = ..."
/// (GenericFormComponent.InsertUpdateRecords) and its duplicate check compares the same three grid columns
/// (GenericMaintanceForm, "bin / ship_via / cc_ship_method"). EF maps that composite key; a missing contract is
/// the empty string in the key and NULL in the column, so the writes go through parameterized SQL that compares
/// ISNULL(contract_cd, '') exactly like the legacy form.
/// </para>
/// </summary>
public sealed class CcShipMethod : SetupEntity
{
    public int ClientId { get; set; }

    /// <summary>Empty when the markup is for every contract of the client (NULL in the column).</summary>
    public string ContractCd { get; set; } = string.Empty;

    public string ShipCd { get; set; } = string.Empty;

    public decimal MarkupPct { get; set; }
}
