using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Geography.Validators;

public sealed class CreateZoneRequestValidator : AbstractValidator<CreateZoneRequest>
{
    public CreateZoneRequestValidator()
    {
        RuleFor(x => x.ZoneId).NotNull();
        RuleFor(x => x.ZoneDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.EmpInd).MaximumLength(1);
        RuleFor(x => x.SiteInd).MaximumLength(1);
        RuleFor(x => x.OrdersInd).MaximumLength(1);
    }
}

public sealed class UpdateZoneRequestValidator : AbstractValidator<UpdateZoneRequest>
{
    public UpdateZoneRequestValidator()
    {
        RuleFor(x => x.ZoneDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.EmpInd).MaximumLength(1);
        RuleFor(x => x.SiteInd).MaximumLength(1);
        RuleFor(x => x.OrdersInd).MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
