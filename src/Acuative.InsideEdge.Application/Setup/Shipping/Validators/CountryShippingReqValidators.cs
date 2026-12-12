using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Validators;

public sealed class CreateCountryShippingReqRequestValidator : AbstractValidator<CreateCountryShippingReqRequest>
{
    public CreateCountryShippingReqRequestValidator()
    {
        RuleFor(x => x.Country).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ReqInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.Comments).MaximumLength(8000);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateCountryShippingReqRequestValidator : AbstractValidator<UpdateCountryShippingReqRequest>
{
    public UpdateCountryShippingReqRequestValidator()
    {
        RuleFor(x => x.Country).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ReqInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.Comments).MaximumLength(8000);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
