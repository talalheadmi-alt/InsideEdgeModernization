using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Validators;

public sealed class CreateVndrTypeRequestValidator : AbstractValidator<CreateVndrTypeRequest>
{
    public CreateVndrTypeRequestValidator()
    {
        RuleFor(x => x.VndrTypeCd).NotEmpty().MaximumLength(2);
        RuleFor(x => x.VndrTypeDesc).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateVndrTypeRequestValidator : AbstractValidator<UpdateVndrTypeRequest>
{
    public UpdateVndrTypeRequestValidator()
    {
        RuleFor(x => x.VndrTypeDesc).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
