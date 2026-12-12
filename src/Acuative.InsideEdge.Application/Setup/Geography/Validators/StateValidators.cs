using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Geography.Validators;

public sealed class CreateStateRequestValidator : AbstractValidator<CreateStateRequest>
{
    public CreateStateRequestValidator()
    {
        RuleFor(x => x.StateCode).NotEmpty().MaximumLength(2);
        RuleFor(x => x.StateName).NotEmpty().MaximumLength(35);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.LatLongInd).MaximumLength(1);
        RuleFor(x => x.LatLongLineNum).DecimalPrecision(8, 4);
        RuleFor(x => x.TaxableServiceInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.TaxableProdInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.TaxableMaintInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.TaxableFreightInd).NotEmpty().MaximumLength(1);
    }
}

public sealed class UpdateStateRequestValidator : AbstractValidator<UpdateStateRequest>
{
    public UpdateStateRequestValidator()
    {
        RuleFor(x => x.StateName).NotEmpty().MaximumLength(35);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.LatLongInd).MaximumLength(1);
        RuleFor(x => x.LatLongLineNum).DecimalPrecision(8, 4);
        RuleFor(x => x.TaxableServiceInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.TaxableProdInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.TaxableMaintInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.TaxableFreightInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
