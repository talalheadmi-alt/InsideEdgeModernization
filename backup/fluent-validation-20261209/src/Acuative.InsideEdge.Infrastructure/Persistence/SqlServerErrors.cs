using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence;

internal static class SqlServerErrors
{
    public static bool IsDuplicateKey(DbUpdateException exception) => Number(exception) is 2601 or 2627;

    public static bool IsConstraintViolation(DbUpdateException exception) => Number(exception) is 547;

    private static int? Number(DbUpdateException exception) => (exception.InnerException as SqlException)?.Number;
}
