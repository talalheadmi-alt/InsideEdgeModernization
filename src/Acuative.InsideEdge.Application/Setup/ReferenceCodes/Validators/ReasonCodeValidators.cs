using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Validators;

public sealed class CreateReasonCodeRequestValidator : AbstractValidator<CreateReasonCodeRequest>
{
    public CreateReasonCodeRequestValidator()
    {
        RuleFor(x => x.ReasonCd).NotEmpty().MaximumLength(8);
        RuleFor(x => x.ReasonCdType).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ReasonDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.CommentsReqInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ReasonCdCategory).MaximumLength(3);
        RuleFor(x => x.ReasonCdSubcategory).MaximumLength(3);
        RuleFor(x => x.ContractCd).MaximumLength(18);
        RuleFor(x => x.ClientUid).MaximumLength(28);
    }
}

public sealed class UpdateReasonCodeRequestValidator : AbstractValidator<UpdateReasonCodeRequest>
{
    public UpdateReasonCodeRequestValidator()
    {
        RuleFor(x => x.ReasonDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.CommentsReqInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ReasonCdCategory).MaximumLength(3);
        RuleFor(x => x.ReasonCdSubcategory).MaximumLength(3);
        RuleFor(x => x.ContractCd).MaximumLength(18);
        RuleFor(x => x.ClientUid).MaximumLength(28);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
