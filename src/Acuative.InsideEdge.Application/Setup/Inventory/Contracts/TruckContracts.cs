namespace Acuative.InsideEdge.Application.Setup.Inventory.Contracts;

/// <summary>
/// One truck of the Trucks screen (dbo.trucks) with the employee it is assigned to: the employee whose
/// employee.truck_id is the truck (the legacy "Assigned To"). Values the legacy procedure stored as NULL (0 and blank
/// text) are null.
/// </summary>
public sealed class TruckDto
{
    public int TruckId { get; set; }

    /// <summary>"Assigned Truck Num": set on a new truck, read-only afterwards.</summary>
    public int? AssignedTruckNumber { get; set; }

    public string? Vin { get; set; }

    public string? KeyNumber { get; set; }

    public int? Year { get; set; }

    public string? Make { get; set; }

    public string? Model { get; set; }

    public int? CapNumber { get; set; }

    public string? LicensePlateNumber { get; set; }

    public string? RegistrationNumber { get; set; }

    public DateTime? RegistrationExpireDate { get; set; }

    public int? Mileage { get; set; }

    public string? Condition { get; set; }

    /// <summary>"AC Indicator": Y or N.</summary>
    public string AcIndicator { get; set; } = string.Empty;

    public string? Comments { get; set; }

    /// <summary>"Active": Y or N. Trucks are deactivated, never deleted.</summary>
    public string ActiveIndicator { get; set; } = string.Empty;

    public string? WexCardNumber { get; set; }

    /// <summary>"GPS Enabled?".</summary>
    public bool GpsEnabled { get; set; }

    public int? AssignedEmployeeId { get; set; }

    public string? AssignedEmployeeLastName { get; set; }

    public string? AssignedEmployeeFirstName { get; set; }

    /// <summary>active_ind of the assigned employee (the legacy screen still shows an inactive one).</summary>
    public string? AssignedEmployeeActiveIndicator { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDate { get; set; }

    /// <summary>"{emp_id} - {Last}, {First}" of <see cref="LastUpdateUserId"/> (only the id when the employee is unknown).</summary>
    public string? LastUpdateUserName { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>The fields a new truck and a truck update share (normalisation and the save checks use them).</summary>
public interface ITruckRequest
{
    string? Vin { get; set; }

    string? KeyNumber { get; set; }

    int? Year { get; set; }

    string? Make { get; set; }

    string? Model { get; set; }

    int? CapNumber { get; set; }

    string? LicensePlateNumber { get; set; }

    string? RegistrationNumber { get; set; }

    DateTime? RegistrationExpireDate { get; set; }

    long? Mileage { get; set; }

    string? Condition { get; set; }

    string? WexCardNumber { get; set; }

    string? AcIndicator { get; set; }

    string? ActiveIndicator { get; set; }

    bool? GpsEnabled { get; set; }

    string? Comments { get; set; }

    /// <summary>The employee to assign the truck to; null leaves the truck unassigned (legacy "Unassign Employee").</summary>
    int? AssignedEmployeeId { get; set; }
}

/// <summary>
/// A new truck. The id is an identity column. Text is trimmed and upper-cased like the legacy text boxes; AC Indicator
/// and Active default to Y and GPS Enabled to false (the legacy check boxes of a new truck).
/// </summary>
public sealed class CreateTruckRequest : ITruckRequest
{
    public int? AssignedTruckNumber { get; set; }

    public string? Vin { get; set; }

    public string? KeyNumber { get; set; }

    public int? Year { get; set; }

    public string? Make { get; set; }

    public string? Model { get; set; }

    public int? CapNumber { get; set; }

    public string? LicensePlateNumber { get; set; }

    public string? RegistrationNumber { get; set; }

    public DateTime? RegistrationExpireDate { get; set; }

    public long? Mileage { get; set; }

    public string? Condition { get; set; }

    public string? WexCardNumber { get; set; }

    public string? AcIndicator { get; set; }

    public string? ActiveIndicator { get; set; }

    public bool? GpsEnabled { get; set; }

    public string? Comments { get; set; }

    public int? AssignedEmployeeId { get; set; }
}

/// <summary>Changes to a truck (the id is in the route; the assigned truck number cannot change). Send the rowVersion you read.</summary>
public sealed class UpdateTruckRequest : ITruckRequest
{
    public string? Vin { get; set; }

    public string? KeyNumber { get; set; }

    public int? Year { get; set; }

    public string? Make { get; set; }

    public string? Model { get; set; }

    public int? CapNumber { get; set; }

    public string? LicensePlateNumber { get; set; }

    public string? RegistrationNumber { get; set; }

    public DateTime? RegistrationExpireDate { get; set; }

    public long? Mileage { get; set; }

    public string? Condition { get; set; }

    public string? WexCardNumber { get; set; }

    public string? AcIndicator { get; set; }

    public string? ActiveIndicator { get; set; }

    public bool? GpsEnabled { get; set; }

    public string? Comments { get; set; }

    public int? AssignedEmployeeId { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>Validated values of a truck save, in the shape of the usp_Trucks_Save parameters.</summary>
public sealed record TruckValues(
    int? AssignedTruckNumber,
    string Vin,
    string? KeyNumber,
    int? Year,
    string? Make,
    string? Model,
    int? CapNumber,
    string? LicensePlateNumber,
    string? RegistrationNumber,
    DateTime? RegistrationExpireDate,
    int Mileage,
    string? Condition,
    string? WexCardNumber,
    string AcIndicator,
    string ActiveIndicator,
    bool GpsEnabled,
    string? Comments);

/// <summary>
/// The truck list: paging, sorting, the Active filter and one legacy "Search By" mode (employeeId, employeeLastName,
/// truckNumber or vin) with its text.
/// </summary>
public sealed class TruckListQuery
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = SharedKernel.Paging.PageRequest.DefaultPageSize;

    public string? SortBy { get; set; }

    public bool Descending { get; set; }

    public bool ActiveOnly { get; set; }

    public string? SearchBy { get; set; }

    public string? Search { get; set; }
}

/// <summary>A validated truck list request: at most one search condition and a sort key of <see cref="TruckText.SortFields"/>.</summary>
public sealed record TruckSearch(int Page, int PageSize, string? SortBy, bool Descending, bool ActiveOnly)
{
    /// <summary>Trucks of this employee (legacy search by Employee ID).</summary>
    public int? EmployeeId { get; init; }

    /// <summary>Trucks of active employees whose last name starts with the text (legacy search by Employee Last Name).</summary>
    public string? EmployeeLastNamePrefix { get; init; }

    /// <summary>The truck with this assigned truck number (legacy search by Assigned Truck Num).</summary>
    public int? TruckNumber { get; init; }

    /// <summary>Trucks whose VIN starts with the text (legacy search by VIN).</summary>
    public string? VinPrefix { get; init; }
}

/// <summary>
/// An employee of the Assigned To, Driver and Approved By dropdowns (legacy GetEmployeeDetails: last name, first name,
/// id, type, state and the truck the employee has).
/// </summary>
public sealed class TruckEmployeeOption
{
    public int EmployeeId { get; set; }

    public string? LastName { get; set; }

    public string? FirstName { get; set; }

    public string? EmployeeTypeCode { get; set; }

    public string? State { get; set; }

    public string ActiveIndicator { get; set; } = string.Empty;

    public int? TruckId { get; set; }

    public int? AssignedTruckNumber { get; set; }

    public string? Vin { get; set; }
}

/// <summary>One row of the Truck History popup (dbo.truck_chg, written by usp_Trucks_AssignedTo).</summary>
public sealed class TruckHistoryDto
{
    public int TruckId { get; set; }

    public DateTime AssignDate { get; set; }

    public int? FromEmployeeId { get; set; }

    /// <summary>"{id} - {Last}, {First}".</summary>
    public string? FromEmployeeName { get; set; }

    public int? ToEmployeeId { get; set; }

    public string? ToEmployeeName { get; set; }

    public int LastUpdateUserId { get; set; }

    public string? LastUpdateUserName { get; set; }

    public DateTime LastUpdateDate { get; set; }
}

/// <summary>
/// One record of the Truck Maintenance popup (dbo.truck_maint). <see cref="MaintenanceDate"/> is the key: the date the
/// user entered plus the server time of the save.
/// </summary>
public sealed class TruckMaintenanceDto
{
    public int TruckId { get; set; }

    public DateTime MaintenanceDate { get; set; }

    public int? Mileage { get; set; }

    public string? ServicedBy { get; set; }

    public decimal MaintenanceAmount { get; set; }

    public string? PurchaseOrderNumber { get; set; }

    public string? Comments { get; set; }

    public int? DriverEmployeeId { get; set; }

    /// <summary>"{Last}, {First}" of an active driver, otherwise the id (legacy driver_name).</summary>
    public string? DriverName { get; set; }

    public int? ApprovedByEmployeeId { get; set; }

    /// <summary>"{Last}, {First}" of an active approver, otherwise the id (legacy approved_name).</summary>
    public string? ApprovedByName { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDate { get; set; }

    public string? LastUpdateUserName { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// A new or changed maintenance record. Only the date of <see cref="MaintenanceDate"/> is used. Serviced By and PO
/// Number are upper-cased; an empty amount is 0.00. Updates send the rowVersion they read.
/// </summary>
public sealed class SaveTruckMaintenanceRequest
{
    public DateTime? MaintenanceDate { get; set; }

    public long? Mileage { get; set; }

    public string? ServicedBy { get; set; }

    public decimal? MaintenanceAmount { get; set; }

    public string? PurchaseOrderNumber { get; set; }

    public string? Comments { get; set; }

    public int? DriverEmployeeId { get; set; }

    public int? ApprovedByEmployeeId { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>Validated values of a maintenance save (the store writes them as they are).</summary>
public sealed record TruckMaintenanceValues(
    DateTime MaintenanceDate,
    int? Mileage,
    string? ServicedBy,
    decimal MaintenanceAmount,
    string? PurchaseOrderNumber,
    string? Comments,
    int? DriverEmployeeId,
    int? ApprovedByEmployeeId);

/// <summary>The signed-in user's level of the legacy sub-form permission "TruckMaintain" (Update, View or None).</summary>
public sealed record TruckOptions(string MaintenancePermission);

/// <summary>The legacy captions of the Trucks and Truck Maintenance screens (the validation messages use them).</summary>
public static class TruckCaptions
{
    public const string AssignedTruckNumber = "Assigned Truck Num";
    public const string Vin = "VIN";
    public const string KeyNumber = "Key Num";
    public const string Make = "Make";
    public const string Model = "Model";
    public const string Year = "Year";
    public const string CapNumber = "Cap Num";
    public const string LicensePlateNumber = "Lic Plate";
    public const string RegistrationNumber = "Registration";
    public const string RegistrationExpireDate = "Reg Exp Date";
    public const string Mileage = "Mileage";
    public const string Condition = "Condition";
    public const string WexCardNumber = "WEX Card Num";
    public const string AcIndicator = "AC Indicator";
    public const string ActiveIndicator = "Active";
    public const string GpsEnabled = "GPS Enabled?";
    public const string Comments = "Comments";
    public const string MaintenanceDate = "Maint Date";
    public const string ServicedBy = "Serviced By";
    public const string MaintenanceAmount = "Maint Amt";
    public const string PurchaseOrderNumber = "PO Number";
}

/// <summary>Limits and search modes of the Trucks screen.</summary>
public static class TruckText
{
    public const string SearchByEmployeeId = "employeeId";
    public const string SearchByEmployeeLastName = "employeeLastName";
    public const string SearchByTruckNumber = "truckNumber";
    public const string SearchByVin = "vin";

    /// <summary>assigned_truck_num and cap_num are smallint columns (legacy range check 0 to 32767).</summary>
    public const int MaxSmallNumber = 32767;

    /// <summary>The legacy search text box of Employee ID and Assigned Truck Num takes 5 digits.</summary>
    public const int MaxSearchDigits = 5;

    /// <summary>The legacy search combo of Employee Last Name and VIN takes 30 characters.</summary>
    public const int MaxSearchText = 30;

    /// <summary>Legacy rule: the year can be at most two years after the current year.</summary>
    public const int YearsAhead = 2;

    /// <summary>The legacy Maint Amt cell takes 6 whole digits and 2 decimals (decimal(8, 2) column).</summary>
    public const decimal MaxMaintenanceAmount = 999999.99m;

    /// <summary>Range of the legacy Reg Exp Date picker (smalldatetime column).</summary>
    public static readonly DateTime MinRegistrationDate = new(1900, 1, 1);

    public static readonly DateTime MaxRegistrationDate = new(2079, 6, 6);

    /// <summary>The fields the truck list can be sorted by (JSON names of <see cref="TruckDto"/>, plus the assigned employee name).</summary>
    public static IReadOnlyList<string> SortFields { get; } =
    [
        "truckId", "assignedTruckNumber", "vin", "year", "make", "model", "licensePlateNumber", "mileage",
        "activeIndicator", "gpsEnabled", "assignedEmployeeName", "lastUpdateDate",
    ];
}
