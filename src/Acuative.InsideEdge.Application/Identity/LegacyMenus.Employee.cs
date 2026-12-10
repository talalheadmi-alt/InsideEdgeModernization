namespace Acuative.InsideEdge.Application.Identity;

public static partial class LegacyMenus
{
    /// <summary>
    /// Field-level permission (operation) of "Employee": the legacy address control empAddressControl (Country, State,
    /// City and Zip). AssignFieldLevelPermissions("Employee") makes it read-only without Update on this operation.
    /// </summary>
    public const string EmployeeAddressOperation = "empAddressControl";
}
