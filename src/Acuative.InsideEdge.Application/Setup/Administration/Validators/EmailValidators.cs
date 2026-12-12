using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Administration.Validators;

public sealed class CreateEmailRequestValidator : AbstractValidator<CreateEmailRequest>
{
    public CreateEmailRequestValidator()
    {
        RuleFor(x => x.EmailResourceName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.EmailFrom).NotEmpty().MaximumLength(500);
        RuleFor(x => x.EmailTo).NotEmpty().MaximumLength(500);
        RuleFor(x => x.EmailCc).MaximumLength(500);
        RuleFor(x => x.EmailSubject).MaximumLength(100);
        RuleFor(x => x.EmailBody).NotEmpty();
        RuleFor(x => x.Comments).MaximumLength(1000);
        RuleFor(x => x.EmailBcc).MaximumLength(500);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.MimeType).MaximumLength(64);
    }
}

public sealed class UpdateEmailRequestValidator : AbstractValidator<UpdateEmailRequest>
{
    public UpdateEmailRequestValidator()
    {
        RuleFor(x => x.EmailResourceName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.EmailFrom).NotEmpty().MaximumLength(500);
        RuleFor(x => x.EmailTo).NotEmpty().MaximumLength(500);
        RuleFor(x => x.EmailCc).MaximumLength(500);
        RuleFor(x => x.EmailSubject).MaximumLength(100);
        RuleFor(x => x.EmailBody).NotEmpty();
        RuleFor(x => x.Comments).MaximumLength(1000);
        RuleFor(x => x.EmailBcc).MaximumLength(500);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.MimeType).MaximumLength(64);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
