using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Validators;

public sealed class CreateCarrierPicCdRequestValidator : AbstractValidator<CreateCarrierPicCdRequest>
{
    public CreateCarrierPicCdRequestValidator()
    {
        RuleFor(x => x.CarrierId).NotNull();
        RuleFor(x => x.PicCd).NotEmpty().MaximumLength(7);
        RuleFor(x => x.PicCdDesc).MaximumLength(25);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateCarrierPicCdRequestValidator : AbstractValidator<UpdateCarrierPicCdRequest>
{
    public UpdateCarrierPicCdRequestValidator()
    {
        RuleFor(x => x.PicCdDesc).MaximumLength(25);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
