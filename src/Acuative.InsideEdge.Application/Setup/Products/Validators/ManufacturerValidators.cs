using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Validators;

/// <summary>
/// SetupValidatorParityTests checks that; the country check needs the database and is in ManufacturerService.
/// </summary>
public sealed class CreateManufacturerRequestValidator : AbstractValidator<CreateManufacturerRequest>
{
    public CreateManufacturerRequestValidator() => ManufacturerRules.Apply(this);
}

public sealed class UpdateManufacturerRequestValidator : AbstractValidator<UpdateManufacturerRequest>
{
    public UpdateManufacturerRequestValidator()
    {
        ManufacturerRules.Apply(this);
        RuleFor(x => x.RowVersion).NotNull();
    }
}

internal static class ManufacturerRules
{
    public static void Apply<T>(AbstractValidator<T> validator) where T : IManufacturerRequest
    {
        validator.RuleFor(x => x.ManufName).NotEmpty().MaximumLength(35);
        validator.RuleFor(x => x.ManufShortName).NotEmpty().MaximumLength(8);
        validator.RuleFor(x => x.ManufAddr1).MaximumLength(100);
        validator.RuleFor(x => x.ManufAddr2).MaximumLength(100);
        validator.RuleFor(x => x.ManufCity).MaximumLength(35);
        validator.RuleFor(x => x.ManufState).MaximumLength(3);
        validator.RuleFor(x => x.ManufZip).NotEmpty().MaximumLength(9);
        validator.RuleFor(x => x.ManufPhoneNum).NotEmpty().MaximumLength(20);
        validator.RuleFor(x => x.ManufPhoneExt).MaximumLength(10)
            .Matches(ManufacturerText.DigitsOnly).WithMessage(_ => ErrorMessages.DigitsOnly);
        validator.RuleFor(x => x.ManufCountry).NotEmpty().MaximumLength(3);
        validator.RuleFor(x => x.GlManufCd).NotEmpty().MaximumLength(2)
            .Matches(ManufacturerText.GlManufCodePattern).WithMessage(_ => ErrorMessages.ManufacturerGlCodeInvalid);
        validator.RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}
