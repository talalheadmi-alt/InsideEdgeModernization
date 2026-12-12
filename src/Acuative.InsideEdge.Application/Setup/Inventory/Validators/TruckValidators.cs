using System.Linq.Expressions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Services;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Validators;

/// <summary>
/// Field rules of the legacy Trucks screen (Trucks.cs SaveTruckDetails and the limits of Trucks.designer.cs), with the
/// legacy captions. The rules that need the database or today's date (truck number already used, active employee,
/// year at most two years ahead) are in TruckService. The legacy text boxes strip the characters &lt; and &gt;.
/// </summary>
public sealed class CreateTruckRequestValidator : AbstractValidator<CreateTruckRequest>
{
    public CreateTruckRequestValidator()
    {
        RuleFor(x => x.AssignedTruckNumber).NotNull().WithName(TruckCaptions.AssignedTruckNumber)
            .InclusiveBetween(1, TruckText.MaxSmallNumber).WithMessage(_ => ErrorMessages.TruckNumberRange);
        TruckRules.Apply(this);
    }
}

public sealed class UpdateTruckRequestValidator : AbstractValidator<UpdateTruckRequest>
{
    public UpdateTruckRequestValidator() => TruckRules.Apply(this);
}

/// <summary>Field rules of one Truck Maintenance record (legacy TruckMaintain.cs grid limits and btnSav_Click).</summary>
public sealed class SaveTruckMaintenanceRequestValidator : AbstractValidator<SaveTruckMaintenanceRequest>
{
    public SaveTruckMaintenanceRequestValidator()
    {
        RuleFor(x => x.MaintenanceDate).NotNull().WithName(TruckCaptions.MaintenanceDate);
        RuleFor(x => x.Mileage).InclusiveBetween(0L, int.MaxValue).WithName(TruckCaptions.Mileage)
            .WithMessage(_ => ErrorMessages.TruckMileageRange);
        TruckRules.Text(this, x => x.ServicedBy, TruckCaptions.ServicedBy, 15);
        RuleFor(x => x.MaintenanceAmount).InclusiveBetween(0m, TruckText.MaxMaintenanceAmount).WithName(TruckCaptions.MaintenanceAmount)
            .WithMessage(_ => ErrorMessages.TruckMaintenanceAmountRange)
            .DecimalPrecision(8, 2);
        TruckRules.Text(this, x => x.PurchaseOrderNumber, TruckCaptions.PurchaseOrderNumber, 20);
        RuleFor(x => x.Comments).MaximumLength(500).WithName(TruckCaptions.Comments);
    }
}

internal static class TruckRules
{
    public static void Apply<T>(AbstractValidator<T> validator) where T : ITruckRequest
    {
        validator.RuleFor(x => x.Vin).NotEmpty().WithName(TruckCaptions.Vin).MaximumLength(30)
            .Must(NoAngleBrackets).WithMessage(_ => ErrorMessages.AngleBracketsNotAllowed);
        Text(validator, x => x.KeyNumber, TruckCaptions.KeyNumber, 10);
        Text(validator, x => x.Make, TruckCaptions.Make, 25);
        Text(validator, x => x.Model, TruckCaptions.Model, 25);
        Text(validator, x => x.LicensePlateNumber, TruckCaptions.LicensePlateNumber, 8);
        Text(validator, x => x.RegistrationNumber, TruckCaptions.RegistrationNumber, 20);
        Text(validator, x => x.Condition, TruckCaptions.Condition, 10);
        Text(validator, x => x.WexCardNumber, TruckCaptions.WexCardNumber, 20);
        validator.RuleFor(x => x.CapNumber).InclusiveBetween(0, TruckText.MaxSmallNumber).WithName(TruckCaptions.CapNumber)
            .WithMessage(_ => ErrorMessages.TruckCapNumberRange);
        validator.RuleFor(x => x.Mileage).NotNull().WithName(TruckCaptions.Mileage)
            .InclusiveBetween(0L, int.MaxValue).WithMessage(_ => ErrorMessages.TruckMileageRange);
        validator.RuleFor(x => x.RegistrationExpireDate)
            .InclusiveBetween(TruckText.MinRegistrationDate, TruckText.MaxRegistrationDate).WithName(TruckCaptions.RegistrationExpireDate)
            .WithMessage(_ => ErrorMessages.TruckRegistrationDateRange);
        validator.RuleFor(x => x.AcIndicator).NotEmpty().WithName(TruckCaptions.AcIndicator).YesNoFlag();
        validator.RuleFor(x => x.ActiveIndicator).NotEmpty().WithName(TruckCaptions.ActiveIndicator).YesNoFlag();
        validator.RuleFor(x => x.GpsEnabled).NotNull().WithName(TruckCaptions.GpsEnabled);
        validator.RuleFor(x => x.Comments).MaximumLength(255).WithName(TruckCaptions.Comments);
    }

    public static void Text<T>(AbstractValidator<T> validator, Expression<Func<T, string?>> property, string caption, int maxLength) =>
        validator.RuleFor(property).MaximumLength(maxLength).WithName(caption)
            .Must(NoAngleBrackets).WithMessage(_ => ErrorMessages.AngleBracketsNotAllowed);

    private static bool NoAngleBrackets(string? value) => value is null || value.IndexOfAny(['<', '>']) < 0;
}
