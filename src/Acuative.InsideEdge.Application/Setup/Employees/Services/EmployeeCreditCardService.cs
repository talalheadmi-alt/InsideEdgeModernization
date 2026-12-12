using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

/// <summary>
/// The Credit Cards tab of the Employee form (legacy SaveCredit, ValidateCreditDetails and usp_employee_i_u_emp_credit).
/// A new card has an active credit card type, a number (upper case, at most 15 characters) and an expiration date later
/// than today; the same type and number once per employee (811). A saved card changes only its expiration date and
/// must match the row version read; a removal too.
/// </summary>
public sealed class EmployeeCreditCardService(
    IUnitOfWork unitOfWork,
    IEmployeeQueries queries,
    IEmployeeStore store,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IEmployeeCreditCardService
{
    public const int TypeCodeMaxLength = 10;

    public const int NumberMaxLength = 15;

    public async Task<Result<IReadOnlyList<EmployeeCreditCardDto>>> GetAsync(int employeeId, CancellationToken ct = default)
    {
        if (employeeId <= 0 || !await queries.ExistsAsync(employeeId, ct))
        {
            return GenericErrors.NotFound;
        }

        return Result<IReadOnlyList<EmployeeCreditCardDto>>.Success(await queries.GetCreditCardsAsync(employeeId, ct));
    }

    public Task<IReadOnlyList<EmployeeCodeOption>> GetTypesAsync(CancellationToken ct = default) => queries.GetCreditCardTypesAsync(ct);

    public async Task<Result<EmployeeCreditCardDto>> AddAsync(int employeeId, CreateEmployeeCreditCardRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if (employeeId <= 0 || !await queries.ExistsAsync(employeeId, ct))
        {
            return GenericErrors.NotFound;
        }

        var errors = new FieldErrors();
        var typeCode = Upper(request.CreditCardTypeCode);
        if (typeCode is null)
        {
            errors.Add(nameof(CreateEmployeeCreditCardRequest.CreditCardTypeCode), PhoneNumberRules.Required("Credit Card Type"));
        }
        else if (typeCode.Length > TypeCodeMaxLength || (await queries.GetCreditCardTypesAsync(ct)).All(t => !EmployeeRules.Same(t.Code, typeCode)))
        {
            errors.Add(nameof(CreateEmployeeCreditCardRequest.CreditCardTypeCode), ErrorMessages.LookupValueInvalid);
        }

        var number = Upper(request.CreditCardNumber);
        if (number is null)
        {
            errors.Add(nameof(CreateEmployeeCreditCardRequest.CreditCardNumber), PhoneNumberRules.Required("Credit Card Number"));
        }
        else if (number.Length > NumberMaxLength)
        {
            errors.Add(nameof(CreateEmployeeCreditCardRequest.CreditCardNumber), PhoneNumberRules.TooLong(NumberMaxLength));
        }

        var expireDate = CheckExpireDate(request.ExpireDate, nameof(CreateEmployeeCreditCardRequest.ExpireDate), errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var cards = await queries.GetCreditCardsAsync(employeeId, ct);
        if (cards.Any(c => EmployeeRules.Same(c.CreditCardTypeCode, typeCode) && EmployeeRules.Same(c.CreditCardNumber, number)))
        {
            return ObjectValidator.Field(nameof(CreateEmployeeCreditCardRequest.CreditCardNumber), ErrorMessages.EmployeeCreditCardDuplicate);
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                token => store.InsertCreditCardAsync(employeeId, new EmployeeCreditCardValues(typeCode!, number!, expireDate), userId, token), ct: ct);
        }
        catch (DuplicateKeyException)
        {
            return ObjectValidator.Field(nameof(CreateEmployeeCreditCardRequest.CreditCardNumber), ErrorMessages.EmployeeCreditCardDuplicate);
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return await FindAsync(employeeId, typeCode!, number!, ct);
    }

    public async Task<Result<EmployeeCreditCardDto>> UpdateAsync(
        int employeeId, string typeCode, UpdateEmployeeCreditCardRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if (request.RowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        if (employeeId <= 0 || !await queries.ExistsAsync(employeeId, ct))
        {
            return GenericErrors.NotFound;
        }

        var number = Upper(request.CreditCardNumber);
        var card = (await queries.GetCreditCardsAsync(employeeId, ct))
            .FirstOrDefault(c => EmployeeRules.Same(c.CreditCardTypeCode, typeCode) && EmployeeRules.Same(c.CreditCardNumber, number));
        if (card is null)
        {
            return GenericErrors.NotFound;
        }

        var errors = new FieldErrors();
        var expireDate = CheckExpireDate(request.ExpireDate, nameof(UpdateEmployeeCreditCardRequest.ExpireDate), errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var values = new EmployeeCreditCardValues(card.CreditCardTypeCode.Trim(), card.CreditCardNumber.Trim(), expireDate);
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.UpdateCreditCardAsync(employeeId, values, request.RowVersion, userId, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }

        return await FindAsync(employeeId, values.TypeCode, values.Number, ct);
    }

    public async Task<Result> RemoveAsync(int employeeId, string typeCode, byte[]? rowVersion, CancellationToken ct = default)
    {
        if (rowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        if (employeeId <= 0 || !await queries.ExistsAsync(employeeId, ct))
        {
            return GenericErrors.NotFound;
        }

        var cards = await queries.GetCreditCardsAsync(employeeId, ct);
        if (cards.All(c => !EmployeeRules.Same(c.CreditCardTypeCode, typeCode)))
        {
            return GenericErrors.NotFound;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.DeleteCreditCardAsync(employeeId, typeCode.Trim().ToUpperInvariant(), rowVersion, token), ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }

        return Result.Success();
    }

    /// <summary>ValidateCreditDetails: required, later than today (844) and inside the smalldatetime range (5033).</summary>
    private DateTime CheckExpireDate(DateTime? value, string field, FieldErrors errors)
    {
        if (value is null)
        {
            errors.Add(field, PhoneNumberRules.Required("Expiration Date"));
            return default;
        }

        var date = value.Value.Date;
        if (!EmployeeRules.IsInDateRange(date))
        {
            errors.Add(field, ErrorMessages.EmployeeDateOutOfRange);
        }
        else if (date <= timeProvider.GetLocalNow().Date)
        {
            errors.Add(field, ErrorMessages.EmployeeCreditCardExpired);
        }

        return date;
    }

    private async Task<Result<EmployeeCreditCardDto>> FindAsync(int employeeId, string typeCode, string number, CancellationToken ct)
    {
        var saved = (await queries.GetCreditCardsAsync(employeeId, ct))
            .FirstOrDefault(c => EmployeeRules.Same(c.CreditCardTypeCode, typeCode) && EmployeeRules.Same(c.CreditCardNumber, number));
        return saved is null ? GenericErrors.NotFound : saved;
    }

    private static string? Upper(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
