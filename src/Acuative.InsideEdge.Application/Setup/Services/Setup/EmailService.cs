using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class EmailService(
    IUnitOfWork unitOfWork,
    IReadRepository<Email> reader,
    IValidator<CreateEmailRequest> createValidator,
    IValidator<UpdateEmailRequest> updateValidator)
    : GenericService<Email, EmailDto, CreateEmailRequest, UpdateEmailRequest>(unitOfWork, reader, createValidator, updateValidator), IEmailService
{
    protected override Task<Error?> ValidateCreateAsync(CreateEmailRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.EmailFrom, request.EmailTo, request.EmailCc));

    protected override Task<Error?> ValidateUpdateAsync(Email existing, UpdateEmailRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.EmailFrom, request.EmailTo, request.EmailCc));

    /// <summary>5023: every address of From, To and CC must be an e-mail address.</summary>
    private static Error? Check(string? from, string? to, string? cc)
    {
        var errors = new FieldErrors();
        AutomatedReportChecks.CheckEmails(errors, nameof(CreateEmailRequest.EmailFrom), from);
        AutomatedReportChecks.CheckEmails(errors, nameof(CreateEmailRequest.EmailTo), to);
        AutomatedReportChecks.CheckEmails(errors, nameof(CreateEmailRequest.EmailCc), cc);
        return errors.ToError();
    }
}
