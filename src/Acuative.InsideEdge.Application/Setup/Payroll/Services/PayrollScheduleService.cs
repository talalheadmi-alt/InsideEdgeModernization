using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Payroll.Contracts;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Domain.Setup.Payroll;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Payroll.Services;

public sealed class PayrollScheduleService(
    IUnitOfWork unitOfWork,
    IReadRepository<PayrollSchedule> reader,
    IValidator<CreatePayrollScheduleRequest> createValidator,
    IValidator<UpdatePayrollScheduleRequest> updateValidator)
    : GenericService<PayrollSchedule, PayrollScheduleDto, CreatePayrollScheduleRequest, UpdatePayrollScheduleRequest>(unitOfWork, reader, createValidator, updateValidator), IPayrollScheduleService
{
    protected override Task<Error?> ValidateCreateAsync(CreatePayrollScheduleRequest request, CancellationToken ct)
    {
        var errors = new FieldErrors();
        LegacyFieldChecks.EndNotBeforeStart(errors, nameof(CreatePayrollScheduleRequest.EndDt), request.StartDt, request.EndDt);
        return Task.FromResult(errors.ToError());
    }

    /// <summary>The Pay Date of a saved schedule is read-only on the legacy grid: an update keeps it.</summary>
    protected override Task<Error?> ValidateUpdateAsync(PayrollSchedule existing, UpdatePayrollScheduleRequest request, CancellationToken ct)
    {
        request.PayDt = existing.PayDt;
        return Task.FromResult<Error?>(null);
    }
}
