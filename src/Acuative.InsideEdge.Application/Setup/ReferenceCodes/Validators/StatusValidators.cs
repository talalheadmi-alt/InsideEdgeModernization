using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Validators;

public sealed class CreateStatusRequestValidator : AbstractValidator<CreateStatusRequest>
{
    public CreateStatusRequestValidator()
    {
        RuleFor(x => x.StatusCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.StatusTypeInd).NotEmpty().MaximumLength(5);
        RuleFor(x => x.StatusDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.TableName).NotEmpty().MaximumLength(30);
    }
}

public sealed class UpdateStatusRequestValidator : AbstractValidator<UpdateStatusRequest>
{
    public UpdateStatusRequestValidator()
    {
        RuleFor(x => x.StatusDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.TableName).NotEmpty().MaximumLength(30);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
