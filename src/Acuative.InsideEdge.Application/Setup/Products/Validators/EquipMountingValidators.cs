using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Validators;

public sealed class CreateEquipMountingRequestValidator : AbstractValidator<CreateEquipMountingRequest>
{
    public CreateEquipMountingRequestValidator()
    {
        RuleFor(x => x.EquipMountingCd).NotEmpty().MaximumLength(10);
        RuleFor(x => x.EquipMountingDesc).NotEmpty().MaximumLength(35);
    }
}

public sealed class UpdateEquipMountingRequestValidator : AbstractValidator<UpdateEquipMountingRequest>
{
    public UpdateEquipMountingRequestValidator()
    {
        RuleFor(x => x.EquipMountingDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
