using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Validators;

public sealed class CreateContractApprovalRequestValidator : AbstractValidator<CreateContractApprovalRequest>
{
    public CreateContractApprovalRequestValidator()
    {
        RuleFor(x => x.ContractApprovalCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ContractApprovalDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}

public sealed class UpdateContractApprovalRequestValidator : AbstractValidator<UpdateContractApprovalRequest>
{
    public UpdateContractApprovalRequestValidator()
    {
        RuleFor(x => x.ContractApprovalDesc).NotEmpty().MaximumLength(35);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
