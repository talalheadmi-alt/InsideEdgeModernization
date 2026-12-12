using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Labor.Validators;

public sealed class CreateOrderLaborTypeRequestValidator : AbstractValidator<CreateOrderLaborTypeRequest>
{
    public CreateOrderLaborTypeRequestValidator()
    {
        RuleFor(x => x.OrderLaborTypeCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.OrderLaborTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateOrderLaborTypeRequestValidator : AbstractValidator<UpdateOrderLaborTypeRequest>
{
    public UpdateOrderLaborTypeRequestValidator()
    {
        RuleFor(x => x.OrderLaborTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
