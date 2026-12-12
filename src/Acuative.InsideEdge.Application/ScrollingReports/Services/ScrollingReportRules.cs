using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.ScrollingReports.Services;

/// <summary>Rules every Scrolling Reports screen shares (legacy ScrollingReports and ScrollingRpt base classes).</summary>
internal static class ScrollingReportRules
{
    public const string WarehouseField = "warehouseId";

    /// <summary>Legacy ScrollingReports.LoadTimer: an interval outside 1 to 6 minutes falls back to 1 minute.</summary>
    public static int RefreshSeconds(int configured) => configured is < 60 or > 360 ? 60 : configured;

    /// <summary>Legacy ScrollingRpt.RefreshEvery: 0 to 3600 seconds, anything else is 0 (no automatic refresh).</summary>
    public static int CabinetRefreshSeconds(int configured) => configured is < 0 or > 3600 ? 0 : configured;

    /// <summary>The warehouse list, the refresh interval and the user's level of the screen's refresh operation.</summary>
    public static async Task<ScrollingReportOptionsDto> OptionsAsync(
        IWarehouseQueries warehouses,
        IPermissionService permissions,
        ICurrentUser currentUser,
        string menu,
        string refreshOperation,
        int refreshSeconds,
        CancellationToken ct)
    {
        var canStop = currentUser.EmployeeId is { } employeeId
            && await permissions.GetOperationLevelAsync(employeeId, menu, refreshOperation, ct) == PermissionLevel.Update;
        return new ScrollingReportOptionsDto(refreshSeconds, canStop, await warehouses.GetParentWarehousesAsync(ct));
    }

    /// <summary>Legacy message 234 when no warehouse is selected. Returns the warehouse id, or null with the error added.</summary>
    public static int? Warehouse(int? warehouseId, FieldErrors errors)
    {
        if (warehouseId is > 0)
        {
            return warehouseId;
        }

        errors.Add(WarehouseField, ErrorMessages.ScrollingSelectWarehouse);
        return null;
    }

    /// <summary>A procedure's CONVERT(..., 101) text ("MM/dd/yyyy"), or null when blank or not a date.</summary>
    public static DateTime? LegacyDate(string? text) =>
        DateTime.TryParseExact(text?.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    /// <summary>The legacy grids show a "Y" indicator as Yes and anything else as No.</summary>
    public static string YesNo(string? indicator) => Is(indicator, "Y") ? "Yes" : "No";

    public static bool Is(string? value, string expected) => string.Equals(value?.Trim(), expected, StringComparison.Ordinal);
}
