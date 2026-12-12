using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Application.Setup.Labor.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Labor.Services;

/// <summary>
/// The labor rates of a client contract (legacy Client Profile\LaborRates.cs and usp_ClientContractLaborRates over
/// dbo.cc_labor_rates): one rate per day (1 Sunday to 7 Saturday, 8 Holiday) and hour (1 to 24), always read and written
/// for one contract. Every call needs the legacy sub-form permission "labor rates" of "Client Profile" (View to read,
/// Update to write). Save Changes (mode SCM) updates the cells whose curr_timestamp still matches and inserts the
/// missing ones in one transaction; a finalized contract is read-only. Copy (mode SFA) replaces the rates with those
/// of another contract, or with the standard rates (client -1, contract DEFAULT) when the user accepts them.
/// </summary>
public sealed class LaborRateService(
    IUnitOfWork unitOfWork,
    ILaborRateQueries queries,
    ILaborRateStore store,
    IPermissionService permissions,
    ICurrentUser currentUser) : ILaborRateService
{
    public const string ForbiddenCode = "labor_rates.forbidden";
    public const string ContractFinalizedCode = "labor_rates.contract_finalized";
    public const string CopySourceNotFoundCode = "labor_rates.copy_source_not_found";
    public const string CopySourceEmptyCode = "labor_rates.copy_source_empty";

    /// <summary>rate and hours are decimal(5,2).</summary>
    private const int ValuePrecision = 5;
    private const int ValueScale = 2;

    public async Task<Result<IReadOnlyList<LaborRateClientOption>>> SearchClientsAsync(string? search, CancellationToken ct = default)
    {
        if (await RequireAsync(PermissionLevel.View, ct) is { } denied)
        {
            return denied;
        }

        var text = Clean(search);
        if (text is null)
        {
            return Result<IReadOnlyList<LaborRateClientOption>>.Success([]);
        }

        if (text.Length > LaborRateText.ClientSearchMaxLength)
        {
            text = text[..LaborRateText.ClientSearchMaxLength];
        }

        int? clientId = int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var id) ? id : null;
        return Result<IReadOnlyList<LaborRateClientOption>>.Success(
            await queries.SearchClientsAsync(clientId, text, LaborRateText.ClientSearchLimit, ct));
    }

    public async Task<Result<IReadOnlyList<LaborRateContractOption>>> GetContractsAsync(int clientId, CancellationToken ct = default)
    {
        if (await RequireAsync(PermissionLevel.View, ct) is { } denied)
        {
            return denied;
        }

        return Result<IReadOnlyList<LaborRateContractOption>>.Success(await queries.GetContractsAsync(clientId, ct));
    }

    public async Task<Result<LaborRateSheetDto>> GetSheetAsync(int clientId, string? contractCd, CancellationToken ct = default)
    {
        if (await RequireAsync(PermissionLevel.View, ct) is { } denied)
        {
            return denied;
        }

        var errors = new FieldErrors();
        var contract = ContractCode(errors, "ContractCd", contractCd, "Contract Cd");
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var facts = await queries.FindContractAsync(clientId, contract!, ct);
        return facts is null ? GenericErrors.NotFound : await LoadSheetAsync(facts, ct);
    }

    public async Task<Result<LaborRateSaveResult>> SaveAsync(SaveLaborRatesRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await RequireAsync(PermissionLevel.Update, ct) is { } denied)
        {
            return denied;
        }

        var errors = new FieldErrors();
        if (request.ClientId is null)
        {
            errors.Add(nameof(SaveLaborRatesRequest.ClientId), PhoneNumberRules.Required("Client Id"));
        }

        var contractCd = ContractCode(errors, nameof(SaveLaborRatesRequest.ContractCd), request.ContractCd, "Contract Cd");
        var cells = ParseCells(errors, request.Rates);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var facts = await queries.FindContractAsync(request.ClientId!.Value, contractCd!, ct);
        if (facts is null)
        {
            return GenericErrors.NotFound;
        }

        if (facts.IsFinalized)
        {
            return Finalized;
        }

        var userId = currentUser.EmployeeId!.Value;
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(token => store.SaveRatesAsync(facts.ClientId, facts.ContractCd, cells, userId, token), ct: ct);
        }
        catch (Exception ex) when (ex is ConcurrencyConflictException or DuplicateKeyException)
        {
            return GenericErrors.ConcurrencyConflict;
        }

        // Legacy message 136 counts the grid rows (hours) that had a change.
        var hours = cells.Select(cell => cell.HourId).Distinct().Count();
        return new LaborRateSaveResult(hours, await LoadSheetAsync(facts, ct));
    }

    public async Task<Result<LaborRateCopyResult>> CopyAsync(CopyLaborRatesRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await RequireAsync(PermissionLevel.Update, ct) is { } denied)
        {
            return denied;
        }

        var errors = new FieldErrors();
        if (request.ClientId is null)
        {
            errors.Add(nameof(CopyLaborRatesRequest.ClientId), PhoneNumberRules.Required("Client Id"));
        }

        var contractCd = ContractCode(errors, nameof(CopyLaborRatesRequest.ContractCd), request.ContractCd, "Contract Cd");
        var fromClientId = LaborRateText.StandardClientId;
        var fromContractCd = LaborRateText.StandardContractCd;
        if (!request.UseStandardRates)
        {
            // Legacy btnCpyLbrRateFrmAnother_Click: message 138 for a missing contract or client (txtContractNum is upper case).
            if (Upper(request.FromContractCd) is not { } source)
            {
                errors.Add(nameof(CopyLaborRatesRequest.FromContractCd), ErrorMessages.LaborCodeRateCopyContractRequired);
            }
            else if (source.Length > LaborRateText.ContractCdMaxLength)
            {
                errors.Add(nameof(CopyLaborRatesRequest.FromContractCd), PhoneNumberRules.TooLong(LaborRateText.ContractCdMaxLength));
            }
            else
            {
                fromContractCd = source;
            }

            if (request.FromClientId is { } sourceClient)
            {
                fromClientId = sourceClient;
            }
            else
            {
                errors.Add(nameof(CopyLaborRatesRequest.FromClientId), ErrorMessages.LaborCodeRateCopyClientRequired);
            }
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        // Legacy message 760: a contract is not copied onto itself (the copy would delete its rates first).
        if (fromClientId == request.ClientId && Same(fromContractCd, contractCd))
        {
            return ObjectValidator.Field(nameof(CopyLaborRatesRequest.FromContractCd), ErrorMessages.LaborCodeRateCopySameContract);
        }

        var target = await queries.FindContractAsync(request.ClientId!.Value, contractCd!, ct);
        if (target is null)
        {
            return GenericErrors.NotFound;
        }

        if (target.IsFinalized)
        {
            return Finalized;
        }

        if (!request.UseStandardRates)
        {
            // Legacy CheckClientContract; when it fails the screen offers the standard rates (message 117).
            var source = await queries.FindContractAsync(fromClientId, fromContractCd, ct);
            if (source is null)
            {
                return Error.NotFound(CopySourceNotFoundCode, ErrorMessages.LaborCodeRateCopySourceNotFound);
            }

            fromContractCd = source.ContractCd;
        }

        var userId = currentUser.EmployeeId!.Value;
        int copied;
        try
        {
            copied = await unitOfWork.ExecuteInTransactionAsync(
                token => store.CopyRatesAsync(target.ClientId, target.ContractCd, fromClientId, fromContractCd, userId, token), ct: ct);
        }
        catch (Exception ex) when (ex is ConcurrencyConflictException or DuplicateKeyException)
        {
            return GenericErrors.ConcurrencyConflict;
        }

        if (copied == 0)
        {
            return Error.Validation(CopySourceEmptyCode, ErrorMessages.LaborCodeRateCopySourceEmpty);
        }

        return new LaborRateCopyResult(copied, await LoadSheetAsync(target, ct));
    }

    private static Error Finalized => Error.Validation(ContractFinalizedCode, ErrorMessages.LaborCodeRateContractFinalized);

    private async Task<LaborRateSheetDto> LoadSheetAsync(LaborRateContractFacts facts, CancellationToken ct) => new()
    {
        ClientId = facts.ClientId,
        ClientName = facts.ClientName,
        ContractCd = facts.ContractCd,
        ContractName = facts.ContractName,
        IsFinalized = facts.IsFinalized,
        Rates = await queries.GetRatesAsync(facts.ClientId, facts.ContractCd, ct),
    };

    /// <summary>The legacy sub-form permission "labor rates" of "Client Profile" (LaborRates opens read-only with View).</summary>
    private async Task<Error?> RequireAsync(PermissionLevel minimum, CancellationToken ct)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var level = await permissions.GetOperationLevelAsync(employeeId, LegacyMenus.LaborRatesMenu, LegacyMenus.LaborRatesOperation, ct);
        if (level >= minimum)
        {
            return null;
        }

        return Error.Forbidden(
            ForbiddenCode,
            minimum == PermissionLevel.Update ? ErrorMessages.LaborCodeRatesUpdateForbidden : ErrorMessages.LaborCodeRatesViewForbidden);
    }

    private static List<LaborRateCellValues> ParseCells(FieldErrors errors, IReadOnlyList<LaborRateCellRequest?>? rates)
    {
        const string field = nameof(SaveLaborRatesRequest.Rates);
        var cells = new List<LaborRateCellValues>();
        if (rates is not { Count: > 0 })
        {
            errors.Add(field, ErrorMessages.LaborCodeRateNoChanges);
            return cells;
        }

        if (rates.Count > LaborRateText.MaxRates)
        {
            errors.Add(field, ErrorMessages.LaborCodeRateTooMany);
            return cells;
        }

        var seen = new HashSet<(int Day, int Hour)>();
        foreach (var rate in rates)
        {
            if (rate is null || rate.DayId is not { } day || day is < 1 or > LaborRateText.Days)
            {
                errors.Add(field, ErrorMessages.LaborCodeRateDayInvalid);
                continue;
            }

            if (rate.HourId is not { } hour || hour is < 1 or > LaborRateText.Hours)
            {
                errors.Add(field, ErrorMessages.LaborCodeRateHourInvalid);
                continue;
            }

            if (!seen.Add((day, hour)))
            {
                errors.Add(field, ErrorMessages.LaborCodeRateDuplicate);
                continue;
            }

            if (rate.StraightTimeRate is not { } straightTimeRate || !IsRateValue(straightTimeRate)
                || rate.MinimumBillingHours is not { } minimumBillingHours || !IsRateValue(minimumBillingHours))
            {
                errors.Add(field, ErrorMessages.LaborCodeRateValueInvalid);
                continue;
            }

            cells.Add(new LaborRateCellValues(
                (byte)day, (byte)hour, straightTimeRate, minimumBillingHours, rate.RowVersion is { Length: > 0 } version ? version : null));
        }

        return cells;
    }

    /// <summary>Legacy message 158: at most 3 digits before and 2 after the decimal point (decimal(5,2)); never negative.</summary>
    private static bool IsRateValue(decimal value) => value >= 0 && DecimalDigits.Fits(value, ValuePrecision, ValueScale);

    private static string? ContractCode(FieldErrors errors, string field, string? value, string label)
    {
        var text = Clean(value);
        if (text is null)
        {
            errors.Add(field, PhoneNumberRules.Required(label));
            return null;
        }

        if (text.Length > LaborRateText.ContractCdMaxLength)
        {
            errors.Add(field, PhoneNumberRules.TooLong(LaborRateText.ContractCdMaxLength));
            return null;
        }

        return text;
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Upper(string? value) => Clean(value)?.ToUpperInvariant();
}
