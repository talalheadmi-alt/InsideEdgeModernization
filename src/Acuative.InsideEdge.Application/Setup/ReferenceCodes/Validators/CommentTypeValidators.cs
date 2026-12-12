using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Validators;

public sealed class CreateCommentTypeRequestValidator : AbstractValidator<CreateCommentTypeRequest>
{
    public CreateCommentTypeRequestValidator()
    {
        RuleFor(x => x.CommentTypeCd).NotEmpty().MaximumLength(16);
        RuleFor(x => x.CommentTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.ProgramInd).NotEmpty().MaximumLength(3);
    }
}

public sealed class UpdateCommentTypeRequestValidator : AbstractValidator<UpdateCommentTypeRequest>
{
    public UpdateCommentTypeRequestValidator()
    {
        RuleFor(x => x.CommentTypeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.ProgramInd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
