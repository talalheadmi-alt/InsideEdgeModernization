using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Employees.Validators;

/// <summary>
/// The field rules of the legacy Employee form that need no database, with the legacy captions. The lookups, the
/// employment type filter, the masks, the LAN ID and same-name checks and the reason code are in EmployeeService.
/// </summary>
public sealed class CreateEmployeeRequestValidator : AbstractValidator<CreateEmployeeRequest>
{
    public CreateEmployeeRequestValidator()
    {
        EmployeeRequestRules.Apply(this);

        // AddEmployee: "while adding new employee hire date is mandatory".
        RuleFor(x => x.HireDate).NotNull().WithName("Hire Date");
        RuleFor(x => x.ShipToHoldIndicator).YesNoFlag().WithName("Ship to Hold?");
    }
}

public sealed class UpdateEmployeeRequestValidator : AbstractValidator<UpdateEmployeeRequest>
{
    public UpdateEmployeeRequestValidator()
    {
        EmployeeRequestRules.Apply(this);
        RuleFor(x => x.ReasonCode).MaximumLength(8).WithName("Reason Code");
        RuleFor(x => x.ReasonComments).MaximumLength(255).WithName("Reason Comments");
    }
}

internal static class EmployeeRequestRules
{
    public static void Apply<T>(AbstractValidator<T> validator) where T : EmployeeRequest
    {
        validator.RuleFor(x => x.LastName).NotEmpty().MaximumLength(30)
            .Must(EmployeeRules.HasNoAngleBrackets).WithMessage(_ => ErrorMessages.EmployeeAngleBrackets).WithName("Last Name");
        validator.RuleFor(x => x.FirstName).NotEmpty().MaximumLength(30)
            .Must(EmployeeRules.HasNoAngleBrackets).WithMessage(_ => ErrorMessages.EmployeeAngleBrackets).WithName("First Name");
        validator.RuleFor(x => x.EmployeeTypeCode).NotEmpty().MaximumLength(4).WithName("Employee Type");
        validator.RuleFor(x => x.EmploymentTypeCode).NotEmpty().MaximumLength(3).WithName("Employment Type");
        validator.RuleFor(x => x.OfficeCode).NotEmpty().MaximumLength(3).WithName("Office");
        validator.RuleFor(x => x.Country).NotEmpty().MaximumLength(3).WithName("Country");
        validator.RuleFor(x => x.TitleCode).MaximumLength(5).WithName("Title");
        validator.RuleFor(x => x.DepartmentId).MaximumLength(6).WithName("Department");
        validator.RuleFor(x => x.Company).MaximumLength(35)
            .Must(EmployeeRules.HasNoAngleBrackets).WithMessage(_ => ErrorMessages.EmployeeAngleBrackets).WithName("Company Name");
        validator.RuleFor(x => x.Address1).MaximumLength(100)
            .Must(EmployeeRules.HasNoAngleBrackets).WithMessage(_ => ErrorMessages.EmployeeAngleBrackets).WithName("Address 1");
        validator.RuleFor(x => x.Address2).MaximumLength(100)
            .Must(EmployeeRules.HasNoAngleBrackets).WithMessage(_ => ErrorMessages.EmployeeAngleBrackets).WithName("Address 2");
        validator.RuleFor(x => x.City).MaximumLength(35).WithName("City");
        validator.RuleFor(x => x.State).MaximumLength(3).WithName("State");
        validator.RuleFor(x => x.Zip).MaximumLength(12).WithName("Zip");
        validator.RuleFor(x => x.Email).MaximumLength(50).WithName("Email Address");
        validator.RuleFor(x => x.PayrollEmail).MaximumLength(50).WithName("Payroll Email");
        validator.RuleFor(x => x.LanId).MaximumLength(50)
            .Must(EmployeeRules.IsLanId).WithMessage(_ => ErrorMessages.EmployeeLanIdInvalid).WithName("LAN ID");
        validator.RuleFor(x => x.PayrollId).MaximumLength(35)
            .Must(EmployeeRules.IsPayrollId).WithMessage(_ => ErrorMessages.EmployeePayrollIdInvalid).WithName("Payroll ID");
        validator.RuleFor(x => x.HireDate).Must(EmployeeRules.IsInDateRange).WithMessage(_ => ErrorMessages.EmployeeDateOutOfRange).WithName("Hire Date");
        validator.RuleFor(x => x.TermDate).Must(EmployeeRules.IsInDateRange).WithMessage(_ => ErrorMessages.EmployeeDateOutOfRange).WithName("Term Date");
        validator.RuleFor(x => x.ActiveIndicator).YesNoFlag().MaximumLength(1).WithName("Active?");
        validator.RuleFor(x => x.ConsultantIndicator).YesNoFlag().MaximumLength(1).WithName("Consultant?");
        validator.RuleFor(x => x.Comments).MaximumLength(255).WithName("Comments");
        validator.RuleFor(x => x.GpsSourceCode).MaximumLength(2).WithName("GPS Source");
    }
}
