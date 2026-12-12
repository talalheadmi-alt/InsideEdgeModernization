using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Administration.Validators;

public sealed class CreateAppVersionRequestValidator : AbstractValidator<CreateAppVersionRequest>
{
    public CreateAppVersionRequestValidator()
    {
        RuleFor(x => x.VersionNum).NotEmpty().MaximumLength(8);
        RuleFor(x => x.VersionDt).NotNull();
        RuleFor(x => x.Comments).MaximumLength(500);
    }
}

public sealed class UpdateAppVersionRequestValidator : AbstractValidator<UpdateAppVersionRequest>
{
    public UpdateAppVersionRequestValidator()
    {
        RuleFor(x => x.VersionDt).NotNull();
        RuleFor(x => x.Comments).MaximumLength(500);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
