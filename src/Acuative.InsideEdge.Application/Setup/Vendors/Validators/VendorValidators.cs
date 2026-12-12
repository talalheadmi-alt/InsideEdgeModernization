using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Services;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Validators;

/// <summary>
/// The field rules of the request attributes (SetupValidatorParityTests checks that). The type, terms, country, zip and
/// phone mask and e-mail checks need the database or the country and are in VendorService.
/// </summary>
public sealed class CreateVendorRequestValidator : AbstractValidator<CreateVendorRequest>
{
    public CreateVendorRequestValidator() => VendorRules.Apply(this);
}

public sealed class UpdateVendorRequestValidator : AbstractValidator<UpdateVendorRequest>
{
    public UpdateVendorRequestValidator()
    {
        VendorRules.Apply(this);
        RuleFor(x => x.RowVersion).NotNull();
    }
}

internal static class VendorRules
{
    public static void Apply<T>(AbstractValidator<T> validator) where T : IVendorRequest
    {
        validator.RuleFor(x => x.VndrName).NotEmpty().MaximumLength(30);
        validator.RuleFor(x => x.VndrTypeCd).NotEmpty().MaximumLength(2);
        validator.RuleFor(x => x.TermsCd).NotEmpty().MaximumLength(10);
        validator.RuleFor(x => x.VndrAddr1).MaximumLength(100);
        validator.RuleFor(x => x.VndrAddr2).MaximumLength(100);
        validator.RuleFor(x => x.VndrCity).MaximumLength(35);
        validator.RuleFor(x => x.VndrState).MaximumLength(3);
        validator.RuleFor(x => x.VndrZip).NotEmpty().MaximumLength(9);
        validator.RuleFor(x => x.VndrCountry).NotEmpty().MaximumLength(3);
        validator.RuleFor(x => x.VndrPhoneNum).NotEmpty().MaximumLength(20);
        validator.RuleFor(x => x.VndrCustId).MaximumLength(30);
        validator.RuleFor(x => x.AcctngVndrCd).MaximumLength(8);
        validator.RuleFor(x => x.FedTaxId).MaximumLength(9)
            .Matches(VendorText.FedTaxIdPattern).WithMessage(_ => ErrorMessages.FederalTaxIdInvalid);
        validator.RuleFor(x => x.VndrWebAddr).MaximumLength(50);
        validator.RuleFor(x => x.VndrEmail).MaximumLength(200);
        validator.RuleFor(x => x.VndrOrdEmail).MaximumLength(200);
        validator.RuleFor(x => x.ActiveInd).YesNoFlag().MaximumLength(1);
    }
}
