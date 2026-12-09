using System.Globalization;

namespace Acuative.InsideEdge.WebApi.Http;

internal static class RouteDate
{
    public static string Format(DateTime value) =>
        value.ToString(value.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
}
