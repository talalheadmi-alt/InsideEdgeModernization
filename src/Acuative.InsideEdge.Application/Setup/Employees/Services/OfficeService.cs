using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

public sealed class OfficeService(
    IUnitOfWork unitOfWork,
    IReadRepository<Office> reader,
    IValidator<CreateOfficeRequest> createValidator,
    IValidator<UpdateOfficeRequest> updateValidator)
    : GenericService<Office, OfficeDto, CreateOfficeRequest, UpdateOfficeRequest>(unitOfWork, reader, createValidator, updateValidator), IOfficeService
{
    protected override Task<Error?> ValidateCreateAsync(CreateOfficeRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.GlDeptCd));

    protected override Task<Error?> ValidateUpdateAsync(Office existing, UpdateOfficeRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.GlDeptCd));

    private static Error? Check(string? glOfficeCode)
    {
        var errors = new FieldErrors();
        LegacyFieldChecks.Digits(errors, nameof(CreateOfficeRequest.GlDeptCd), glOfficeCode);
        return errors.ToError();
    }
}
