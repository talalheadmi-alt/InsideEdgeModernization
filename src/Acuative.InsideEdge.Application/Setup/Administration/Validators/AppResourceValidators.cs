using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Administration.Validators;

public sealed class CreateAppResourceRequestValidator : AbstractValidator<CreateAppResourceRequest>
{
    public CreateAppResourceRequestValidator()
    {
        RuleFor(x => x.AppId).NotNull();
        RuleFor(x => x.GroupId).NotNull();
        RuleFor(x => x.ResourceName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.VarcharValue).MaximumLength(255);
    }
}

public sealed class UpdateAppResourceRequestValidator : AbstractValidator<UpdateAppResourceRequest>
{
    public UpdateAppResourceRequestValidator()
    {
        RuleFor(x => x.AppId).NotNull();
        RuleFor(x => x.GroupId).NotNull();
        RuleFor(x => x.ResourceName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.VarcharValue).MaximumLength(255);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
