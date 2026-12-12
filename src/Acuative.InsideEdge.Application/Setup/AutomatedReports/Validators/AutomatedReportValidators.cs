using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Validators;

/// <summary>
/// Hand-written field rules of the Client Inventory and Client Receiving reports (they mirror the request attributes;
/// SetupValidatorParityTests checks that). E-mail lists, lookups, contracts and flags are checked by the services.
/// </summary>
public sealed class CreateCcRptClientInventoryRequestValidator : AbstractValidator<CreateCcRptClientInventoryRequest>
{
    public CreateCcRptClientInventoryRequestValidator() => AutomatedReportRules.Apply(this);
}

public sealed class UpdateCcRptClientInventoryRequestValidator : AbstractValidator<UpdateCcRptClientInventoryRequest>
{
    public UpdateCcRptClientInventoryRequestValidator()
    {
        AutomatedReportRules.Apply(this);
        RuleFor(x => x.RowVersion).NotNull();
    }
}

public sealed class CreateCcRptClientReceivingRequestValidator : AbstractValidator<CreateCcRptClientReceivingRequest>
{
    public CreateCcRptClientReceivingRequestValidator()
    {
        AutomatedReportRules.Apply(this);
        RuleFor(x => x.SubclientId).MaximumLength(250);
    }
}

public sealed class UpdateCcRptClientReceivingRequestValidator : AbstractValidator<UpdateCcRptClientReceivingRequest>
{
    public UpdateCcRptClientReceivingRequestValidator()
    {
        AutomatedReportRules.Apply(this);
        RuleFor(x => x.SubclientId).MaximumLength(250);
        RuleFor(x => x.RowVersion).NotNull();
    }
}

internal static class AutomatedReportRules
{
    public static void Apply<T>(AbstractValidator<T> validator) where T : IAutomatedReportRequest
    {
        validator.RuleFor(x => x.ClientId).NotNull();
        validator.RuleFor(x => x.ContractCd).MaximumLength(2800);
        validator.RuleFor(x => x.ToEmail).NotEmpty().MaximumLength(1500);
        validator.RuleFor(x => x.BccEmail).MaximumLength(250);
        validator.RuleFor(x => x.RptFreq).NotEmpty().MaximumLength(1);
        validator.RuleFor(x => x.RptFormat).NotEmpty().MaximumLength(15);
        validator.RuleFor(x => x.AppAttributes).MaximumLength(30);
        validator.RuleFor(x => x.Comments).MaximumLength(300);
        validator.RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}
