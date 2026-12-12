using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Validators;

public sealed class CreateContractCoverageRequestValidator : AbstractValidator<CreateContractCoverageRequest>
{
    public CreateContractCoverageRequestValidator()
    {
        RuleFor(x => x.ContractCoverCd).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ContractCoverageDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.ResponseTimeDesc).MaximumLength(10);
        RuleFor(x => x.SpareDesc).MaximumLength(30);
        RuleFor(x => x.LaborProvided).MaximumLength(10);
        RuleFor(x => x.MonitoringInd).MaximumLength(1);
        RuleFor(x => x.DepotInd).MaximumLength(1);
        RuleFor(x => x.ProdInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ResponseTimeCd).MaximumLength(3);
        RuleFor(x => x.CoverageHrs).MaximumLength(20);
        RuleFor(x => x.CoverageDays).MaximumLength(20);
        RuleFor(x => x.TacSupport).MaximumLength(20);
        RuleFor(x => x.SpareResponsibility).MaximumLength(20);
        RuleFor(x => x.ManagedServiceInd).MaximumLength(20);
        RuleFor(x => x.FieldServiceInd).MaximumLength(1);
        RuleFor(x => x.SoftwareInd).MaximumLength(1);
        RuleFor(x => x.RemoteMacInd).MaximumLength(1);
    }
}

public sealed class UpdateContractCoverageRequestValidator : AbstractValidator<UpdateContractCoverageRequest>
{
    public UpdateContractCoverageRequestValidator()
    {
        RuleFor(x => x.ContractCoverageDesc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
        RuleFor(x => x.ResponseTimeDesc).MaximumLength(10);
        RuleFor(x => x.SpareDesc).MaximumLength(30);
        RuleFor(x => x.LaborProvided).MaximumLength(10);
        RuleFor(x => x.MonitoringInd).MaximumLength(1);
        RuleFor(x => x.DepotInd).MaximumLength(1);
        RuleFor(x => x.ProdInd).NotEmpty().MaximumLength(1);
        RuleFor(x => x.ResponseTimeCd).MaximumLength(3);
        RuleFor(x => x.CoverageHrs).MaximumLength(20);
        RuleFor(x => x.CoverageDays).MaximumLength(20);
        RuleFor(x => x.TacSupport).MaximumLength(20);
        RuleFor(x => x.SpareResponsibility).MaximumLength(20);
        RuleFor(x => x.ManagedServiceInd).MaximumLength(20);
        RuleFor(x => x.FieldServiceInd).MaximumLength(1);
        RuleFor(x => x.SoftwareInd).MaximumLength(1);
        RuleFor(x => x.RemoteMacInd).MaximumLength(1);
        RuleFor(x => x.RowVersion).NotNull();
    }
}
