using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Validators;

public sealed class CreateContactTypeRequestValidator : AbstractValidator<CreateContactTypeRequest>
{
    public CreateContactTypeRequestValidator()
    {
        RuleFor(x => x.ContactTypeCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ContactTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateContactTypeRequestValidator : AbstractValidator<UpdateContactTypeRequest>
{
    public UpdateContactTypeRequestValidator()
    {
        RuleFor(x => x.ContactTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
