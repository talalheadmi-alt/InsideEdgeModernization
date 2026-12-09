using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Common.Services;

/// <summary>Errors of the generic CRUD use cases. The messages come from ErrorMessages.resx and are read on each use.</summary>
public static class GenericErrors
{
    public static Error NotFound =>
        Error.NotFound("record.not_found", ErrorMessages.RecordNotFound);

    public static Error KeyRequired =>
        Error.Validation("record.key_required", ErrorMessages.RecordKeyRequired);

    public static Error Duplicate =>
        Error.Conflict("record.duplicate", ErrorMessages.RecordDuplicate);

    public static Error ConcurrencyConflict =>
        Error.Conflict("record.concurrency_conflict", ErrorMessages.RecordConcurrencyConflict);

    public static Error RowVersionRequired =>
        Error.Validation("record.row_version_required", ErrorMessages.RecordRowVersionRequired);

    public static Error InvalidReference =>
        Error.Validation("record.invalid_reference", ErrorMessages.RecordInvalidReference);
}
