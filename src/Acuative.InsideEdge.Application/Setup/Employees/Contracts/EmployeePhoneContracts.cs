namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

/// <summary>
/// An employee of the Employee Phone Numbers search (legacy SQL_GET_ALL_EMP_BY_TYPE_ZONE): the employee with the phone
/// mask of its country. EmployeeTypes lists the descriptions of all its employee types.
/// </summary>
public sealed record EmployeePhoneEmployeeDto(
    int EmployeeId,
    string LastName,
    string FirstName,
    string? City,
    string? State,
    string? Zip,
    string? Country,
    string? OfficeCode,
    int? Region,
    string ConsultantIndicator,
    string ActiveIndicator,
    string EmployeeTypes,
    string? PhoneMask,
    string? UsTerritoryIndicator);

/// <summary>One phone number of an employee (legacy STR_EMPPHONE_SQL). The number is stored without separators in the US, Canada and US territories.</summary>
public sealed record EmployeePhoneDto(
    int PhoneId,
    int EmployeeId,
    string TypeCode,
    string TypeDescription,
    string Number,
    string? Extension,
    int? CarrierId,
    string? CarrierName,
    int? Priority,
    int LastUpdateUserId,
    DateTime LastUpdateDate,
    byte[] RowVersion);

/// <summary>An employee with its phone numbers (the legacy phone grid of the selected employee).</summary>
public sealed record EmployeePhonesDto(EmployeePhoneEmployeeDto Employee, IReadOnlyList<EmployeePhoneDto> Phones);

/// <summary>An active employee phone type (emp_phone_type).</summary>
public sealed record EmployeePhoneTypeOption(string Code, string Description);

/// <summary>A text message carrier (carrier table) with its text message address.</summary>
public sealed record PhoneCarrierOption(int CarrierId, string CarrierName, string? TextMessageAddress);

/// <summary>The legacy employee search: by id, or all employees filtered by type, region and active.</summary>
public sealed record EmployeePhoneEmployeeFilter(int? EmployeeId, string? EmployeeTypeCode, int? Region, bool ActiveOnly);

/// <summary>The fields a phone number can have. Create and update share them.</summary>
public interface IEmployeePhoneRequest
{
    string? TypeCode { get; set; }

    string? Number { get; set; }

    string? Extension { get; set; }

    int? CarrierId { get; set; }

    int? Priority { get; set; }
}

/// <summary>New phone number of an employee (the employee is in the route).</summary>
public sealed class CreateEmployeePhoneRequest : IEmployeePhoneRequest
{
    public string? TypeCode { get; set; }

    public string? Number { get; set; }

    public string? Extension { get; set; }

    public int? CarrierId { get; set; }

    public int? Priority { get; set; }
}

/// <summary>Changes to a phone number. Send the rowVersion you read.</summary>
public sealed class UpdateEmployeePhoneRequest : IEmployeePhoneRequest
{
    public string? TypeCode { get; set; }

    public string? Number { get; set; }

    public string? Extension { get; set; }

    public int? CarrierId { get; set; }

    public int? Priority { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>The checked values of a phone number, ready to store.</summary>
public sealed record EmployeePhoneValues(string TypeCode, string Number, string? Extension, int? CarrierId, byte? Priority);

/// <summary>A phone staged for insert; the id exists after the unit of work saved.</summary>
public sealed class StagedEmployeePhone(Func<int> idAccessor)
{
    public int PhoneId => idAccessor();
}
