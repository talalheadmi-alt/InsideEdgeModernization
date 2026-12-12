using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Employees.Validators;

public sealed class CreateOfficeRequestValidator : AbstractValidator<CreateOfficeRequest>
{
    public CreateOfficeRequestValidator()
    {
        RuleFor(x => x.OfficeCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.OfficeLocation).NotNull();
        RuleFor(x => x.OfficeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.GlDeptCd).MaximumLength(3);
        RuleFor(x => x.OfficeAddr1).MaximumLength(100);
        RuleFor(x => x.OfficeAddr2).MaximumLength(100);
        RuleFor(x => x.OfficeCity).MaximumLength(35);
        RuleFor(x => x.OfficeState).MaximumLength(3);
        RuleFor(x => x.OfficeZip).MaximumLength(9);
        RuleFor(x => x.OfficeCountry).MaximumLength(3);
        RuleFor(x => x.OfficePhone).MaximumLength(20);
        RuleFor(x => x.OfficeFax).MaximumLength(20);
        RuleFor(x => x.OfficeTaxReg).MaximumLength(20);
        RuleFor(x => x.RemitName).MaximumLength(30);
        RuleFor(x => x.RemitAddress1).MaximumLength(100);
        RuleFor(x => x.RemitAddress2).MaximumLength(100);
        RuleFor(x => x.RemitCity).MaximumLength(35);
        RuleFor(x => x.RemitState).MaximumLength(3);
        RuleFor(x => x.RemitZip).MaximumLength(9);
        RuleFor(x => x.RemitCountry).MaximumLength(3);
        RuleFor(x => x.RemitPhone).MaximumLength(20);
        RuleFor(x => x.RemitFax).MaximumLength(20);
        RuleFor(x => x.RemitAttn).MaximumLength(30);
        RuleFor(x => x.RemitEmail).MaximumLength(50);
        RuleFor(x => x.ServiceRepPhone).MaximumLength(20);
        RuleFor(x => x.VndrPoAcctngCd).MaximumLength(3);
        RuleFor(x => x.DefaultCurrency).MaximumLength(3);
        RuleFor(x => x.OfficeName).MaximumLength(50);
    }
}

public sealed class UpdateOfficeRequestValidator : AbstractValidator<UpdateOfficeRequest>
{
    public UpdateOfficeRequestValidator()
    {
        RuleFor(x => x.OfficeLocation).NotNull();
        RuleFor(x => x.OfficeDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.GlDeptCd).MaximumLength(3);
        RuleFor(x => x.OfficeAddr1).MaximumLength(100);
        RuleFor(x => x.OfficeAddr2).MaximumLength(100);
        RuleFor(x => x.OfficeCity).MaximumLength(35);
        RuleFor(x => x.OfficeState).MaximumLength(3);
        RuleFor(x => x.OfficeZip).MaximumLength(9);
        RuleFor(x => x.OfficeCountry).MaximumLength(3);
        RuleFor(x => x.OfficePhone).MaximumLength(20);
        RuleFor(x => x.OfficeFax).MaximumLength(20);
        RuleFor(x => x.OfficeTaxReg).MaximumLength(20);
        RuleFor(x => x.RemitName).MaximumLength(30);
        RuleFor(x => x.RemitAddress1).MaximumLength(100);
        RuleFor(x => x.RemitAddress2).MaximumLength(100);
        RuleFor(x => x.RemitCity).MaximumLength(35);
        RuleFor(x => x.RemitState).MaximumLength(3);
        RuleFor(x => x.RemitZip).MaximumLength(9);
        RuleFor(x => x.RemitCountry).MaximumLength(3);
        RuleFor(x => x.RemitPhone).MaximumLength(20);
        RuleFor(x => x.RemitFax).MaximumLength(20);
        RuleFor(x => x.RemitAttn).MaximumLength(30);
        RuleFor(x => x.RemitEmail).MaximumLength(50);
        RuleFor(x => x.ServiceRepPhone).MaximumLength(20);
        RuleFor(x => x.VndrPoAcctngCd).MaximumLength(3);
        RuleFor(x => x.DefaultCurrency).MaximumLength(3);
        RuleFor(x => x.OfficeName).MaximumLength(50);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
