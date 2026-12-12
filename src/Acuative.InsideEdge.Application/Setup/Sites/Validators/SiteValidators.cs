using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Services;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Sites.Validators;

/// <summary>
/// Field rules of the Sites form with the legacy captions (SitesMaint.designer.cs): required fields, the column sizes,
/// the characters the legacy text boxes refuse and the Y/N flags. They run after SiteService normalised the request;
/// the country, zip, phone, client and code checks need the database and are in SiteService.
/// </summary>
public sealed class CreateSiteRequestValidator : AbstractValidator<CreateSiteRequest>
{
    public CreateSiteRequestValidator() => SiteRules.Apply(this);
}

public sealed class UpdateSiteRequestValidator : AbstractValidator<UpdateSiteRequest>
{
    public UpdateSiteRequestValidator()
    {
        SiteRules.Apply(this);
        RuleFor(x => x.RowVersion).NotNull().WithName("Row Version");
    }
}

internal static class SiteRules
{
    private static readonly char[] AngleBrackets = ['<', '>'];
    private static readonly char[] CodeInvalidCharacters = SiteText.CodeInvalidCharacters.ToCharArray();

    public static void Apply<T>(AbstractValidator<T> validator) where T : ISiteRequest
    {
        validator.RuleFor(x => x.SiteName).NotEmpty().WithName("Site Name").MaximumLength(SiteText.SiteNameMaxLength)
            .Must(NoAngleBrackets).WithMessage(_ => ErrorMessages.SiteAngleBrackets);
        validator.RuleFor(x => x.SiteAddr1).NotEmpty().WithName("Address 1").MaximumLength(SiteText.AddressMaxLength)
            .Must(NoAngleBrackets).WithMessage(_ => ErrorMessages.SiteAngleBrackets);
        validator.RuleFor(x => x.SiteAddr2).MaximumLength(SiteText.AddressMaxLength).WithName("Address 2")
            .Must(NoAngleBrackets).WithMessage(_ => ErrorMessages.SiteAngleBrackets);
        validator.RuleFor(x => x.SiteCity).MaximumLength(SiteText.CityMaxLength).WithName("City")
            .Must(NoAngleBrackets).WithMessage(_ => ErrorMessages.SiteAngleBrackets);
        validator.RuleFor(x => x.SiteState).MaximumLength(SiteText.StateMaxLength).WithName("State")
            .Must(NoAngleBrackets).WithMessage(_ => ErrorMessages.SiteAngleBrackets);
        validator.RuleFor(x => x.SiteZip).NotEmpty().WithName("Zip Code").MaximumLength(SiteText.ZipMaxLength);
        validator.RuleFor(x => x.SiteCountry).NotEmpty().WithName("Country").MaximumLength(SiteText.CountryMaxLength);
        validator.RuleFor(x => x.SitePhoneNum).MaximumLength(SiteText.PhoneMaxLength).WithName("Phone");
        validator.RuleFor(x => x.StoreNum).MaximumLength(SiteText.StoreNumMaxLength).WithName("Store #")
            .Must(ValidCode).WithMessage(_ => ErrorMessages.SiteCodeCharactersInvalid);
        validator.RuleFor(x => x.CustSiteCd).MaximumLength(SiteText.SiteCodeMaxLength).WithName("Site Code")
            .Must(ValidCode).WithMessage(_ => ErrorMessages.SiteCodeCharactersInvalid);
        validator.RuleFor(x => x.Nickname).MaximumLength(SiteText.NicknameMaxLength).WithName("Client Site Name")
            .Must(NoAngleBrackets).WithMessage(_ => ErrorMessages.SiteAngleBrackets);
        validator.RuleFor(x => x.StatusCd).NotEmpty().WithName("Site Status").MaximumLength(SiteText.CodeMaxLength);
        validator.RuleFor(x => x.SiteTypeCd).NotEmpty().WithName("Site Type").MaximumLength(SiteText.CodeMaxLength);
        validator.RuleFor(x => x.ClientUid).MaximumLength(SiteText.ClientUidMaxLength).WithName("Assigned Client");
        validator.RuleFor(x => x.CaLocationCd).MaximumLength(SiteText.LocationCodeMaxLength).WithName("Location Code")
            .Must(value => value is null || !value.Contains(' ', StringComparison.Ordinal)).WithMessage(_ => ErrorMessages.SiteLocationCodeSpaces);
        validator.RuleFor(x => x.IncidentEmails).MaximumLength(SiteText.IncidentEmailsMaxLength).WithName("Incident Emails");
        validator.RuleFor(x => x.ActiveInd).YesNoFlag().WithName("Active");
        validator.RuleFor(x => x.SiteLockedInd).YesNoFlag().WithName("Locked");
    }

    /// <summary>Legacy InvalidChars of Site Name, Address 1, Address 2, City, State and Client Site Name.</summary>
    public static bool NoAngleBrackets(string? value) => value is null || value.IndexOfAny(AngleBrackets) < 0;

    /// <summary>Legacy InvalidChars of Store # and Site Code.</summary>
    public static bool ValidCode(string? value) => value is null || value.IndexOfAny(CodeInvalidCharacters) < 0;
}
