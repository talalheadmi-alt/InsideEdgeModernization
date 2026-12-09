using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Common.Services;

public static class GenericErrors
{
    public static readonly Error NotFound =
        Error.NotFound("record.not_found", "The record was not found.");

    public static readonly Error KeyRequired =
        Error.Validation("record.key_required", "All key fields are required.");

    public static readonly Error Duplicate =
        Error.Conflict("record.duplicate", "A record with the same key already exists.");

    public static readonly Error ConcurrencyConflict =
        Error.Conflict("record.concurrency_conflict", "The record was changed by another user. Reload it and try again.");

    public static readonly Error RowVersionRequired =
        Error.Validation("record.row_version_required", "The record version (rowVersion or If-Match) is required.");

    public static readonly Error InvalidReference =
        Error.Validation("record.invalid_reference", "A value refers to a record that does not exist, or the record is still in use.");
}
