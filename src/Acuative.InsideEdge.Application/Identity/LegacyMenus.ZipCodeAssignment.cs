namespace Acuative.InsideEdge.Application.Identity;

public static partial class LegacyMenus
{
    /// <summary>
    /// Operation (sub-form permission) of "Technician Area Assignment": the Unassigned Zip popup. The legacy form asks
    /// GetSubFormPermission("Technician Area Assignment", "btnUnasszip"); None hides the popup, View makes it read-only.
    /// </summary>
    public const string UnassignedZipCodeOperation = "btnUnasszip";
}
