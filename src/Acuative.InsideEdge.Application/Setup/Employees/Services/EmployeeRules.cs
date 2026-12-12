using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

/// <summary>The field rules of the legacy Employee form (EmployeeProfile.cs) that need no database.</summary>
public static class EmployeeRules
{
    /// <summary>The technician employee type: it filters the employment types by TECH instead of OFFICE.</summary>
    public const string Technician = "TECH";

    /// <summary>reason_cd.reason_cd_type of the employee reason codes.</summary>
    public const string ReasonType = "EMP";

    /// <summary>GPS source "None", the legacy default of a new employee.</summary>
    public const string NoGpsSource = "N";

    /// <summary>GPS source "Vehicle": the legacy list offers it only to an employee with an assigned truck.</summary>
    public const string VehicleGpsSource = "V";

    public const string AllEmploymentTypes = "ALL";

    public const string OfficeEmploymentTypes = "OFFICE";

    /// <summary>The smalldatetime range of the date columns.</summary>
    public static readonly DateTime MinimumDate = new(1900, 1, 1);

    public static readonly DateTime MaximumDate = new(2079, 6, 6);

    /// <summary>Characters the legacy LAN ID text box refuses.</summary>
    private const string LanIdInvalidCharacters = "!\"#$%&'()*+,/:;<=>?@[\\]^`{|}~";

    /// <summary>Characters the legacy Payroll ID text box removes (RemoveSpecialChar Alphanumeric).</summary>
    private const string PayrollIdInvalidCharacters = "~`!@#$%^&*()-_+={[}]\\|:;'\",<.>/?";

    /// <summary>
    /// The temporary password of a new employee lasts one week (legacy usp_employee_i_u_password flag N, "expires 1 week
    /// from today"); a forgotten or reset password keeps the shorter lifetime of the login options.
    /// </summary>
    public static PasswordLifetime NewAccountPasswordLifetime => new() { DatePart = "ww", Value = 1 };

    public static bool Same(string? left, string? right) =>
        string.Equals(left?.Trim() ?? string.Empty, right?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase);

    public static bool HasNoAngleBrackets(string? value) => value is null || value.IndexOfAny(['<', '>']) < 0;

    public static bool IsLanId(string? value) => value is null || value.IndexOfAny(LanIdInvalidCharacters.ToCharArray()) < 0;

    public static bool IsPayrollId(string? value) => value is null || value.IndexOfAny(PayrollIdInvalidCharacters.ToCharArray()) < 0;

    public static bool IsInDateRange(DateTime? value) => value is null || (value.Value.Date >= MinimumDate && value.Value.Date <= MaximumDate);

    /// <summary>
    /// The legacy Employment Type list: types whose consultant_ind is the Consultant setting and whose
    /// employment_type_ind is ALL, or TECH for a technician and OFFICE for every other employee type.
    /// </summary>
    public static bool EmploymentTypeFits(EmploymentTypeLookup type, string? employeeTypeCode, string? consultantIndicator)
    {
        ArgumentNullException.ThrowIfNull(type);
        var group = Same(employeeTypeCode, Technician) ? Technician : OfficeEmploymentTypes;
        return Same(type.ConsultantIndicator, consultantIndicator)
            && (Same(type.EmploymentTypeIndicator, AllEmploymentTypes) || Same(type.EmploymentTypeIndicator, group));
    }

    /// <summary>
    /// The captions of the changed fields that need a reason code (legacy EnableReasonCode / IsDisable): the employee
    /// type, hire date, term date, consultant, active and employment type. Dates compare by day.
    /// </summary>
    public static IReadOnlyList<string> ChangesNeedingReason(EmployeeDto stored, EmployeeSaveValues values)
    {
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(values);

        var changes = new List<string>();
        if (!Same(stored.EmployeeTypeCode, values.EmployeeTypeCode))
        {
            changes.Add("Employee Type");
        }

        if (stored.HireDate?.Date != values.HireDate?.Date)
        {
            changes.Add("Hire Date");
        }

        if (stored.TermDate?.Date != values.TermDate?.Date)
        {
            changes.Add("Term Date");
        }

        if (!Same(stored.ConsultantIndicator, values.ConsultantIndicator))
        {
            changes.Add("Consultant");
        }

        if (!Same(stored.ActiveIndicator, values.ActiveIndicator))
        {
            changes.Add("Active");
        }

        if (!Same(stored.EmploymentTypeCode, values.EmploymentTypeCode))
        {
            changes.Add("Employment Type");
        }

        return changes;
    }
}
