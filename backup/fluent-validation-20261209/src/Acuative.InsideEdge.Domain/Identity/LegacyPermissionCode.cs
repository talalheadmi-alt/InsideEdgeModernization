namespace Acuative.InsideEdge.Domain.Identity;

public static class LegacyPermissionCode
{
    public const string Update = "U";
    public const string View = "V";
    public const string None = "N";

    public static PermissionLevel ToLevel(string? code) => code?.Trim().ToUpperInvariant() switch
    {
        Update => PermissionLevel.Update,
        View => PermissionLevel.View,
        _ => PermissionLevel.None
    };

    public static string ToCode(PermissionLevel level) => level switch
    {
        PermissionLevel.Update => Update,
        PermissionLevel.View => View,
        _ => None
    };
}
