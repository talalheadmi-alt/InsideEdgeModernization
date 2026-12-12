using System.ComponentModel.DataAnnotations.Schema;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Contracts;

/// <summary>
/// One warehouse. Properties marked [NotMapped] are read-only display values filled by the read repository
/// (they are not columns of dbo.warehouse, cannot be sorted or filtered on and are left out of the setup schema).
/// </summary>
public sealed class WarehouseDto
{
    public int WhseId { get; set; }
    public string WhseLocation { get; set; } = string.Empty;
    public string WhseDesc { get; set; } = string.Empty;
    public string? WhseAddr1 { get; set; }
    public string? WhseAddr2 { get; set; }
    public string? WhseCity { get; set; }
    public string? WhseState { get; set; }
    public string? WhseZip { get; set; }
    public string WhsePhoneNum { get; set; } = string.Empty;
    public string WhseCountry { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int? ParentWhseId { get; set; }
    public string TestroomInd { get; set; } = string.Empty;
    public int? EmpId { get; set; }
    public string DepotInd { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    /// <summary>"Last, First" of <see cref="EmpId"/>; null when there is no employee.</summary>
    [NotMapped]
    public string? EmployeeName { get; set; }

    /// <summary>Description of <see cref="ParentWhseId"/>; null when there is no parent.</summary>
    [NotMapped]
    public string? ParentWhseDesc { get; set; }

    /// <summary>"{emp_id} - {Last}, {First}" of <see cref="LastUpdateUserId"/> (only the id when the employee is unknown).</summary>
    [NotMapped]
    public string? LastUpdateUserName { get; set; }
}

/// <summary>A sub-warehouse of a parent warehouse (legacy "View Sub Warehouse").</summary>
public sealed record SubWarehouseDto(int WhseId, string WhseDesc, string TestroomInd, string WhsePhoneNum);

/// <summary>A parent warehouse option: active, no employee and no parent.</summary>
public sealed record ParentWarehouseOption(int WhseId, string WhseDesc, string? WhseAddr1, string? WhseCity, string? WhseState, string? WhseZip);

/// <summary>An employee option of the warehouse form. One row per employee type (an employee can have several).</summary>
public sealed record WarehouseEmployeeOption(int EmpId, string EmpName, string EmpTypeCd, string ActiveInd);

/// <summary>An active country with the input masks of the address and phone fields.</summary>
public sealed record WarehouseCountryOption(string CountryCode, string CountryName, string? ZipMask, string? PhoneMask, string StateReqInd);

/// <summary>An active state of a country.</summary>
public sealed record WarehouseStateOption(string StateCode, string StateName, string Country);
