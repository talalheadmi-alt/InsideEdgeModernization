namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

/// <summary>
/// The employee search (legacy Employee_Search.sql): one employee by id, or the employees whose last name, first name
/// or LAN ID start with the text. Null values do not filter. The result is paged on the server.
/// </summary>
public sealed class EmployeeSearchRequest
{
    public int? EmployeeId { get; set; }

    public string? LastName { get; set; }

    public string? FirstName { get; set; }

    public string? LanId { get; set; }

    public bool ActiveOnly { get; set; }

    /// <summary>One of <see cref="EmployeeListSort.Keys"/> (camelCase); null sorts by last name, first name and id.</summary>
    public string? SortBy { get; set; }

    public bool Descending { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 25;
}

/// <summary>The checked search of <see cref="EmployeeSearchRequest"/>.</summary>
public sealed record EmployeeListFilter(int? EmployeeId, string? LastName, string? FirstName, string? LanId, bool ActiveOnly);

/// <summary>The columns the employee list can be sorted by.</summary>
public static class EmployeeListSort
{
    public static IReadOnlyList<string> Keys { get; } =
    [
        "employeeId", "lastName", "firstName", "employeeTypeDescription", "employmentTypeDescription", "departmentDescription",
        "titleDescription", "officeDescription", "city", "state", "lanId", "email", "activeIndicator", "hireDate", "termDate"
    ];
}

/// <summary>One row of the employee search (the main columns of legacy Employee_Search.sql).</summary>
public sealed class EmployeeListItemDto
{
    public int EmployeeId { get; set; }

    public string LastName { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string? EmployeeTypeCode { get; set; }

    public string? EmployeeTypeDescription { get; set; }

    public string? EmploymentTypeDescription { get; set; }

    public string? DepartmentDescription { get; set; }

    public string? TitleDescription { get; set; }

    public string? OfficeDescription { get; set; }

    public string? City { get; set; }

    public string? State { get; set; }

    public string? Country { get; set; }

    public string? LanId { get; set; }

    public string? Email { get; set; }

    public string ActiveIndicator { get; set; } = string.Empty;

    public string ConsultantIndicator { get; set; } = string.Empty;

    public DateTime? HireDate { get; set; }

    public DateTime? TermDate { get; set; }

    public string? ReportsToName { get; set; }

    public int? WarehouseId { get; set; }
}

/// <summary>
/// One employee as the legacy Employee form shows it (STR_EMP_DETAIL_SQL). The password and SSN columns are never read.
/// The truck columns, ARS Valid and Ship to Hold are display values the form does not change.
/// </summary>
public sealed class EmployeeDto
{
    public int EmployeeId { get; set; }

    public string LastName { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string? EmployeeTypeCode { get; set; }

    public string? EmployeeTypeDescription { get; set; }

    public string? EmploymentTypeCode { get; set; }

    public string? EmploymentTypeDescription { get; set; }

    public string? TitleCode { get; set; }

    public string? TitleDescription { get; set; }

    public string? DepartmentId { get; set; }

    public string? DepartmentDescription { get; set; }

    public int? ReportsTo { get; set; }

    public string? ReportsToName { get; set; }

    public string? OfficeCode { get; set; }

    public string? OfficeDescription { get; set; }

    /// <summary>employee.zone, the legacy "Region".</summary>
    public int? Region { get; set; }

    public int? DispatchZone { get; set; }

    public string? Company { get; set; }

    public string? Address1 { get; set; }

    public string? Address2 { get; set; }

    public string? City { get; set; }

    public string? State { get; set; }

    public string? Zip { get; set; }

    public string? Country { get; set; }

    public string? Email { get; set; }

    public string? PayrollEmail { get; set; }

    public string? LanId { get; set; }

    public string? PayrollId { get; set; }

    public DateTime? HireDate { get; set; }

    public DateTime? TermDate { get; set; }

    public string ActiveIndicator { get; set; } = string.Empty;

    public string ConsultantIndicator { get; set; } = string.Empty;

    public string ShipToHoldIndicator { get; set; } = string.Empty;

    /// <summary>emp_360_valid_ind, the legacy "ARS Valid?" (display only).</summary>
    public string? ArsValidIndicator { get; set; }

    public string? Comments { get; set; }

    public string? GpsSourceCode { get; set; }

    public string? GpsSourceDescription { get; set; }

    public int? TruckId { get; set; }

    /// <summary>The legacy "Assigned Truck" (trucks.assigned_truck_num).</summary>
    public int? AssignedTruckNumber { get; set; }

    public string? TruckActiveIndicator { get; set; }

    public bool? TruckGpsEnabled { get; set; }

    public int? WarehouseId { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDate { get; set; }

    public string? LastUpdateUserName { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>The fields of the legacy Employee form that a save sends (create and update share them).</summary>
public abstract class EmployeeRequest
{
    public string? LastName { get; set; }

    public string? FirstName { get; set; }

    public string? EmployeeTypeCode { get; set; }

    public string? EmploymentTypeCode { get; set; }

    public string? TitleCode { get; set; }

    public string? DepartmentId { get; set; }

    public int? ReportsTo { get; set; }

    public string? OfficeCode { get; set; }

    public int? Region { get; set; }

    public int? DispatchZone { get; set; }

    public string? Company { get; set; }

    public string? Address1 { get; set; }

    public string? Address2 { get; set; }

    public string? City { get; set; }

    public string? State { get; set; }

    public string? Zip { get; set; }

    public string? Country { get; set; }

    public string? Email { get; set; }

    public string? PayrollEmail { get; set; }

    public string? LanId { get; set; }

    public string? PayrollId { get; set; }

    public DateTime? HireDate { get; set; }

    public DateTime? TermDate { get; set; }

    public string? ActiveIndicator { get; set; }

    public string? ConsultantIndicator { get; set; }

    public string? Comments { get; set; }

    public string? GpsSourceCode { get; set; }
}

/// <summary>A new employee. The legacy screen asks before it saves a second employee with the same name.</summary>
public sealed class CreateEmployeeRequest : EmployeeRequest
{
    /// <summary>"Ship to Hold?" can be set only on a new employee (the legacy check box is read-only afterwards).</summary>
    public string? ShipToHoldIndicator { get; set; }

    /// <summary>True once the user confirmed that an employee with the same name is a different person (legacy 10006).</summary>
    public bool AllowSameName { get; set; }
}

/// <summary>Changes to an employee. Send the rowVersion you read.</summary>
public sealed class UpdateEmployeeRequest : EmployeeRequest
{
    /// <summary>Required when the employee type, hire date, term date, consultant, active or employment type changes.</summary>
    public string? ReasonCode { get; set; }

    public string? ReasonComments { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>A new employee with what the legacy screen reported after the save.</summary>
public sealed record EmployeeCreatedDto(EmployeeDto Employee, int? WarehouseId, string? PasswordEmailedTo, string? PasswordNotice);

/// <summary>The checked and normalised values of a save (the parameters of usp_employee_i_u_employee_profile).</summary>
public sealed record EmployeeSaveValues
{
    /// <summary>Null for a new employee.</summary>
    public int? EmployeeId { get; init; }

    public string LastName { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string EmployeeTypeCode { get; init; } = string.Empty;

    public string? EmploymentTypeCode { get; init; }

    public string? TitleCode { get; init; }

    public string? DepartmentId { get; init; }

    public int? ReportsTo { get; init; }

    public string OfficeCode { get; init; } = string.Empty;

    public int? Region { get; init; }

    public int? DispatchZone { get; init; }

    public string? Company { get; init; }

    public string? Address1 { get; init; }

    public string? Address2 { get; init; }

    public string? City { get; init; }

    public string? State { get; init; }

    public string? Zip { get; init; }

    public string Country { get; init; } = string.Empty;

    public string? Email { get; init; }

    public string? PayrollEmail { get; init; }

    public string? LanId { get; init; }

    public string? PayrollId { get; init; }

    public DateTime? HireDate { get; init; }

    public DateTime? TermDate { get; init; }

    public string ActiveIndicator { get; init; } = "Y";

    public string ConsultantIndicator { get; init; } = "N";

    public string ShipToHoldIndicator { get; init; } = "N";

    public string? Comments { get; init; }

    public string GpsSourceCode { get; init; } = "N";

    public bool GpsEnabled { get; init; }

    public int? WarehouseId { get; init; }

    public string? ReasonCode { get; init; }

    public string? ReasonComments { get; init; }

    public byte[]? RowVersion { get; init; }
}

/// <summary>What usp_employee_i_u_employee_profile returned: the employee id and, for a new employee, its new warehouse.</summary>
public sealed record EmployeeSaveOutcome(int EmployeeId, int? WarehouseId);

/// <summary>A code and its description (titles, departments, offices, GPS sources, credit card types).</summary>
public sealed record EmployeeCodeOption(string Code, string Description);

/// <summary>An active employee type; Y makes Region or Dispatch Zone required (emp_type.zone_req_ind, dispatch_zone_req_ind).</summary>
public sealed record EmployeeTypeLookup(string Code, string Description, string ZoneRequiredIndicator, string DispatchZoneRequiredIndicator);

/// <summary>
/// An active employment type (emp_employment_type). The legacy list shows the types whose consultant_ind is the
/// Consultant setting and whose employment_type_ind is ALL, or TECH for technicians and OFFICE for the others.
/// </summary>
public sealed record EmploymentTypeLookup(
    string Code, string Description, string ConsultantIndicator, string? EmploymentTypeIndicator, string PayrollEmailIndicator);

/// <summary>An active employee reason code (reason_cd of type EMP).</summary>
public sealed record EmployeeReasonOption(string Code, string Description, string CommentsRequiredIndicator);

/// <summary>An active employee of the legacy "Reports To" list.</summary>
public sealed record EmployeeReportsToOption(int EmployeeId, string Name, string? EmployeeTypeDescription);

/// <summary>The legacy field-level permission of the address fields: Update, View or None.</summary>
public sealed record EmployeeOptions(string AddressPermission);

/// <summary>One change of an employee (emp_chg, legacy View Employee History).</summary>
public sealed class EmployeeHistoryDto
{
    public int EmployeeId { get; set; }

    public DateTime LastChangedDate { get; set; }

    public string? OldEmployeeType { get; set; }

    public string? NewEmployeeType { get; set; }

    public string? Reason { get; set; }

    public DateTime? OldHireDate { get; set; }

    public DateTime? NewHireDate { get; set; }

    public DateTime? OldTermDate { get; set; }

    public DateTime? NewTermDate { get; set; }

    public string? OldConsultantIndicator { get; set; }

    public string? NewConsultantIndicator { get; set; }

    public string? LastUpdateUserName { get; set; }

    public DateTime LastUpdateDate { get; set; }

    public string? Comments { get; set; }

    public string? OldEmploymentType { get; set; }

    public string? NewEmploymentType { get; set; }

    public string? OldActiveIndicator { get; set; }

    public string? NewActiveIndicator { get; set; }
}

/// <summary>A skill of the employee (legacy Skill Codes tab, STR_EMPSKILL_SQL).</summary>
public sealed class EmployeeSkillDto
{
    public string SkillCode { get; set; } = string.Empty;

    public string SkillDescription { get; set; } = string.Empty;

    public string? SkillActiveIndicator { get; set; }

    public decimal Proficiency { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDate { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>Add a skill, or change the skill and proficiency of one (send the rowVersion you read to change one).</summary>
public sealed class SaveEmployeeSkillRequest
{
    public string? SkillCode { get; set; }

    /// <summary>0.5 to 3.0 in steps of 0.5; a new skill defaults to 1.0.</summary>
    public decimal? Proficiency { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>A corporate credit card of the employee (legacy Credit Cards tab, emp_credit).</summary>
public sealed class EmployeeCreditCardDto
{
    public string CreditCardTypeCode { get; set; } = string.Empty;

    public string CreditCardDescription { get; set; } = string.Empty;

    public string CreditCardNumber { get; set; } = string.Empty;

    public DateTime ExpireDate { get; set; }

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDate { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>A new credit card of the employee.</summary>
public sealed class CreateEmployeeCreditCardRequest
{
    public string? CreditCardTypeCode { get; set; }

    public string? CreditCardNumber { get; set; }

    public DateTime? ExpireDate { get; set; }
}

/// <summary>A new expiration date (the type and number of a saved card cannot change). Send the rowVersion you read.</summary>
public sealed class UpdateEmployeeCreditCardRequest
{
    public string? CreditCardNumber { get; set; }

    public DateTime? ExpireDate { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>The checked values of a credit card.</summary>
public sealed record EmployeeCreditCardValues(string TypeCode, string Number, DateTime ExpireDate);
