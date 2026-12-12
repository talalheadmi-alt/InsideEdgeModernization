using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Domain.Setup.Scheduling;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Scheduling.Services;

public sealed class ConfirmedApptmtService(
    IUnitOfWork unitOfWork,
    IReadRepository<ConfirmedApptmt> reader,
    IValidator<CreateConfirmedApptmtRequest> createValidator,
    IValidator<UpdateConfirmedApptmtRequest> updateValidator)
    : GenericService<ConfirmedApptmt, ConfirmedApptmtDto, CreateConfirmedApptmtRequest, UpdateConfirmedApptmtRequest>(unitOfWork, reader, createValidator, updateValidator), IConfirmedApptmtService
{
    protected override Task<Error?> ValidateCreateAsync(CreateConfirmedApptmtRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.DueTime));

    protected override Task<Error?> ValidateUpdateAsync(ConfirmedApptmt existing, UpdateConfirmedApptmtRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.DueTime));

    private static Error? Check(string? dueTime)
    {
        var errors = new FieldErrors();
        LegacyFieldChecks.Time(errors, nameof(CreateConfirmedApptmtRequest.DueTime), dueTime);
        return errors.ToError();
    }
}
