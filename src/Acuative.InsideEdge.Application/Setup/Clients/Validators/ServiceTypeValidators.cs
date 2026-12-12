using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Validators;

public sealed class CreateServiceTypeRequestValidator : AbstractValidator<CreateServiceTypeRequest>
{
    public CreateServiceTypeRequestValidator()
    {
        RuleFor(x => x.ServiceTypeCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ServiceTypeDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.CommonInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ReportableInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.MaintInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.GlServiceCd).MaximumLength(3);
        RuleFor(x => x.TktTypeInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.AutoRmaInd).MaximumLength(1);
        RuleFor(x => x.StagingInd).MaximumLength(1);
        RuleFor(x => x.MaintResponseInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.EmpOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.VndrOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ClientOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.EngineeringInd).MaximumLength(1);
        RuleFor(x => x.BillableInd).MaximumLength(1);
        RuleFor(x => x.St360ValidInd).MaximumLength(1);
        RuleFor(x => x.InternalTktInd).MaximumLength(1);
        RuleFor(x => x.CoordInd).MaximumLength(1);
        RuleFor(x => x.TaxCdType).MaximumLength(20);
        RuleFor(x => x.CommentTypePrefix).MaximumLength(3);
        RuleFor(x => x.ImplInd).MaximumLength(1);
        RuleFor(x => x.RemoteImplInd).MaximumLength(1);
        RuleFor(x => x.AllowDispatchInd).MaximumLength(1);
        RuleFor(x => x.AllowRemoteInd).MaximumLength(1);
        RuleFor(x => x.DefOrderLaborTypeCd).MaximumLength(3);
    }
}

public sealed class UpdateServiceTypeRequestValidator : AbstractValidator<UpdateServiceTypeRequest>
{
    public UpdateServiceTypeRequestValidator()
    {
        RuleFor(x => x.ServiceTypeDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.CommonInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ReportableInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.MaintInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.GlServiceCd).MaximumLength(3);
        RuleFor(x => x.TktTypeInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.AutoRmaInd).MaximumLength(1);
        RuleFor(x => x.StagingInd).MaximumLength(1);
        RuleFor(x => x.MaintResponseInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.EmpOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.VndrOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ClientOrderInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.EngineeringInd).MaximumLength(1);
        RuleFor(x => x.BillableInd).MaximumLength(1);
        RuleFor(x => x.St360ValidInd).MaximumLength(1);
        RuleFor(x => x.InternalTktInd).MaximumLength(1);
        RuleFor(x => x.CoordInd).MaximumLength(1);
        RuleFor(x => x.TaxCdType).MaximumLength(20);
        RuleFor(x => x.CommentTypePrefix).MaximumLength(3);
        RuleFor(x => x.ImplInd).MaximumLength(1);
        RuleFor(x => x.RemoteImplInd).MaximumLength(1);
        RuleFor(x => x.AllowDispatchInd).MaximumLength(1);
        RuleFor(x => x.AllowRemoteInd).MaximumLength(1);
        RuleFor(x => x.DefOrderLaborTypeCd).MaximumLength(3);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
