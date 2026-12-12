using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Validators;

public sealed class CreateCcRptCodeOffRequestValidator : AbstractValidator<CreateCcRptCodeOffRequest>
{
    public CreateCcRptCodeOffRequestValidator()
    {
        RuleFor(x => x.ContractCd).NotEmpty().MaximumLength(18);
        RuleFor(x => x.ClientId).NotNull();
        RuleFor(x => x.ToEmail).NotEmpty().MaximumLength(1500);
        RuleFor(x => x.BccEmail).MaximumLength(250);
        RuleFor(x => x.RptFreq).NotEmpty().MaximumLength(1);
        RuleFor(x => x.RptFormat).NotEmpty().MaximumLength(15);
        RuleFor(x => x.Comments).MaximumLength(300);
        RuleFor(x => x.XmlExportPath).MaximumLength(1000);
    }
}

public sealed class UpdateCcRptCodeOffRequestValidator : AbstractValidator<UpdateCcRptCodeOffRequest>
{
    public UpdateCcRptCodeOffRequestValidator()
    {
        RuleFor(x => x.ContractCd).NotEmpty().MaximumLength(18);
        RuleFor(x => x.ClientId).NotNull();
        RuleFor(x => x.ToEmail).NotEmpty().MaximumLength(1500);
        RuleFor(x => x.BccEmail).MaximumLength(250);
        RuleFor(x => x.RptFreq).NotEmpty().MaximumLength(1);
        RuleFor(x => x.RptFormat).NotEmpty().MaximumLength(15);
        RuleFor(x => x.Comments).MaximumLength(300);
        RuleFor(x => x.XmlExportPath).MaximumLength(1000);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
