using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Validators;

public sealed class CreateCcRptClientInvLevelsRequestValidator : AbstractValidator<CreateCcRptClientInvLevelsRequest>
{
    public CreateCcRptClientInvLevelsRequestValidator()
    {
        RuleFor(x => x.ContractCd).NotEmpty().MaximumLength(18);
        RuleFor(x => x.ClientId).NotNull();
        RuleFor(x => x.ToEmail).NotEmpty().MaximumLength(1500);
        RuleFor(x => x.BccEmail).MaximumLength(250);
        RuleFor(x => x.RptFreq).NotEmpty().MaximumLength(1);
        RuleFor(x => x.RptFormat).NotEmpty().MaximumLength(15);
        RuleFor(x => x.OutputDetail).NotNull();
        RuleFor(x => x.Comments).MaximumLength(300);
    }
}

public sealed class UpdateCcRptClientInvLevelsRequestValidator : AbstractValidator<UpdateCcRptClientInvLevelsRequest>
{
    public UpdateCcRptClientInvLevelsRequestValidator()
    {
        RuleFor(x => x.ContractCd).NotEmpty().MaximumLength(18);
        RuleFor(x => x.ClientId).NotNull();
        RuleFor(x => x.ToEmail).NotEmpty().MaximumLength(1500);
        RuleFor(x => x.BccEmail).MaximumLength(250);
        RuleFor(x => x.RptFreq).NotEmpty().MaximumLength(1);
        RuleFor(x => x.RptFormat).NotEmpty().MaximumLength(15);
        RuleFor(x => x.OutputDetail).NotNull();
        RuleFor(x => x.Comments).MaximumLength(300);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
