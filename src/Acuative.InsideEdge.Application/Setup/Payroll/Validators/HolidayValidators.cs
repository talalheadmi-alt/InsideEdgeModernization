using Acuative.InsideEdge.Application.Setup.Payroll.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Payroll.Validators;

public sealed class CreateHolidayRequestValidator : AbstractValidator<CreateHolidayRequest>
{
    public CreateHolidayRequestValidator()
    {
        RuleFor(x => x.HolidayDt).NotNull();
        RuleFor(x => x.HolidayName).NotEmpty().MaximumLength(30);
    }
}

public sealed class UpdateHolidayRequestValidator : AbstractValidator<UpdateHolidayRequest>
{
    public UpdateHolidayRequestValidator()
    {
        RuleFor(x => x.HolidayName).NotEmpty().MaximumLength(30);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
