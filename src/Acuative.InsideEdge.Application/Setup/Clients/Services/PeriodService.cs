using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Domain.Setup.Clients;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Services;

public sealed class PeriodService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<Period> reader,
    IValidator<CreatePeriodRequest> createValidator,
    IValidator<UpdatePeriodRequest> updateValidator)
    : GenericService<Period, PeriodDto, CreatePeriodRequest, UpdatePeriodRequest>(unitOfWork, reader, createValidator, updateValidator), IPeriodService
{
    protected override IBusinessDataStore BusinessData => businessData;

    protected override Task<Error?> ValidateCreateAsync(CreatePeriodRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.StartDt, request.EndDt));

    protected override Task<Error?> ValidateUpdateAsync(Period existing, UpdatePeriodRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.StartDt, request.EndDt));

    private static Error? Check(DateTime? start, DateTime? end)
    {
        var errors = new FieldErrors();
        LegacyFieldChecks.EndNotBeforeStart(errors, nameof(CreatePeriodRequest.EndDt), start, end);
        return errors.ToError();
    }
}
