using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Services;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Validators;

/// <summary>
/// SetupValidatorParityTests checks that; the rules that need the database are in WarehouseService.
/// </summary>
public sealed class CreateWarehouseRequestValidator : AbstractValidator<CreateWarehouseRequest>
{
    public CreateWarehouseRequestValidator() => WarehouseRules.Apply(this);
}

public sealed class UpdateWarehouseRequestValidator : AbstractValidator<UpdateWarehouseRequest>
{
    public UpdateWarehouseRequestValidator()
    {
        WarehouseRules.Apply(this);
        RuleFor(x => x.RowVersion).NotNull();
    }
}

internal static class WarehouseRules
{
    public static void Apply<T>(AbstractValidator<T> validator) where T : IWarehouseRequest
    {
        validator.RuleFor(x => x.WhseLocation).NotEmpty().MaximumLength(30)
            .Matches(WarehouseText.NoAngleBrackets).WithMessage(_ => ErrorMessages.AngleBracketsNotAllowed);
        validator.RuleFor(x => x.WhseDesc).NotEmpty().MaximumLength(65)
            .Matches(WarehouseText.NoAngleBrackets).WithMessage(_ => ErrorMessages.AngleBracketsNotAllowed);
        validator.RuleFor(x => x.WhseAddr1).MaximumLength(100);
        validator.RuleFor(x => x.WhseAddr2).MaximumLength(100);
        validator.RuleFor(x => x.WhseCity).MaximumLength(35);
        validator.RuleFor(x => x.WhseState).MaximumLength(3);
        validator.RuleFor(x => x.WhseZip).NotEmpty().MaximumLength(9);
        validator.RuleFor(x => x.WhsePhoneNum).NotEmpty().MaximumLength(20);
        validator.RuleFor(x => x.WhseCountry).NotEmpty().MaximumLength(3);
        validator.RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        validator.RuleFor(x => x.TestroomInd).YesNoFlag().MaximumLength(1);
        validator.RuleFor(x => x.DepotInd).YesNoFlag().MaximumLength(1);
        validator.RuleFor(x => x.Comments).MaximumLength(500);
    }
}
