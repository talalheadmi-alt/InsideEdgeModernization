namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>Legacy scalar functions of dbo, callable inside EF LINQ queries only (registered in AppDbContext).</summary>
internal static class DatabaseFunctions
{
    /// <summary>dbo.f_get_region(@zip char(9), @country_cd char(3)) returns smallint.</summary>
    public static short? GetRegion(string? zip, string? countryCode) => throw new NotSupportedException("dbo.f_get_region runs only inside a database query.");

    /// <summary>dbo.f_get_dispatch_zone(@zip char(9), @country_cd char(3)) returns smallint.</summary>
    public static short? GetDispatchZone(string? zip, string? countryCode) => throw new NotSupportedException("dbo.f_get_dispatch_zone runs only inside a database query.");

    /// <summary>dbo.f_concat(@str1 varchar(2000), @separator varchar(1000), @str2 varchar(2000)) returns varchar(3000).</summary>
    public static string? Concat(string? first, string? separator, string? second) => throw new NotSupportedException("dbo.f_concat runs only inside a database query.");
}
