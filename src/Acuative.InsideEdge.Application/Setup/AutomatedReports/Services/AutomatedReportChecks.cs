using System.Globalization;
using System.Text.RegularExpressions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;

/// <summary>
/// Normalisation and save checks the Client Inventory and Client Receiving report screens share
/// (legacy MaintainUnified CellValidating / RowValidating and the grid editors).
/// </summary>
internal static partial class AutomatedReportChecks
{
    /// <summary>Separator of the multi-value columns (contract_cd, subclient_id, app_attributes); the report daemons split on it.</summary>
    public const char ListSeparator = ',';

    /// <summary>Separator of the e-mail lists.</summary>
    public const char EmailSeparator = ';';

    /// <summary>Legacy CommonUtility.isEmail.</summary>
    [GeneratedRegex(@"^([a-zA-Z0-9_\-\.]+)@((\[[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\.)|(([a-zA-Z0-9\-]+\.)+))([a-zA-Z]{2,4}|[0-9]{1,3})(\]?)$")]
    private static partial Regex LegacyEmail();

    public static bool IsEmail(string value) => LegacyEmail().IsMatch(value);

    public static async Task<bool> AllowsMultipleContractsAsync(
        IPermissionService permissions, ICurrentUser currentUser, string menuName, string operationName, CancellationToken ct) =>
        currentUser.EmployeeId is { } employeeId
        && await permissions.GetOperationLevelAsync(employeeId, menuName, operationName, ct) == PermissionLevel.Update;

    /// <summary>Trims the text, removes empty and repeated list items; on create a missing ActiveInd is 'Y'.</summary>
    public static void Normalize(IAutomatedReportRequest request, bool isCreate)
    {
        request.ContractCd = JoinList(request.ContractCd, upper: false);
        request.ToEmail = Clean(request.ToEmail);
        request.BccEmail = Clean(request.BccEmail);
        request.RptFreq = Upper(request.RptFreq);
        request.RptFormat = Upper(request.RptFormat);
        request.AppAttributes = JoinList(request.AppAttributes, upper: false);
        request.Comments = Clean(request.Comments);
        request.ActiveInd = Upper(request.ActiveInd) ?? (isCreate ? ActiveFlag.Yes : null);
    }

    /// <summary>The checks both reports run once the field validators passed.</summary>
    public static async Task CheckAsync(
        FieldErrors errors,
        IAutomatedReportRequest request,
        IAutomatedReportQueries queries,
        bool allowMultipleContracts,
        string reportTypeGroup,
        CancellationToken ct)
    {
        var clientId = request.ClientId!.Value;
        var clientExists = await queries.ClientExistsAsync(clientId, ct);
        if (!clientExists)
        {
            errors.Add(nameof(IAutomatedReportRequest.ClientId), ErrorMessages.ClientNotFound);
        }

        var contracts = SplitList(request.ContractCd);
        if (!allowMultipleContracts && contracts.Count == 0)
        {
            errors.Add(nameof(IAutomatedReportRequest.ContractCd), ErrorMessages.ReportContractRequired);
        }
        else if (!allowMultipleContracts && contracts.Count > 1)
        {
            errors.Add(nameof(IAutomatedReportRequest.ContractCd), ErrorMessages.ReportSingleContract);
        }

        if (clientExists && contracts.Count > 0)
        {
            var known = (await queries.GetContractCodesAsync(clientId, ct)).Select(c => c.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var contract in contracts.Where(c => !known.Contains(c)))
            {
                errors.Add(nameof(IAutomatedReportRequest.ContractCd), Format(ErrorMessages.ReportContractNotOfClient, contract));
            }
        }

        CheckEmails(errors, nameof(IAutomatedReportRequest.ToEmail), request.ToEmail);
        CheckEmails(errors, nameof(IAutomatedReportRequest.BccEmail), request.BccEmail);

        if (!AutomatedReportLists.Frequencies.Any(f => f.Value == request.RptFreq))
        {
            errors.Add(nameof(IAutomatedReportRequest.RptFreq), ErrorMessages.LookupValueInvalid);
        }

        if (!AutomatedReportLists.Formats.Any(f => f.Value == request.RptFormat))
        {
            errors.Add(nameof(IAutomatedReportRequest.RptFormat), ErrorMessages.LookupValueInvalid);
        }

        await CheckLookupAsync(errors, nameof(IAutomatedReportRequest.ReportType), request.ReportType, reportTypeGroup, queries, ct);

        var attributes = SplitList(request.AppAttributes);
        if (attributes.Count > AutomatedReportLists.MaxSerialAttributes)
        {
            errors.Add(nameof(IAutomatedReportRequest.AppAttributes), ErrorMessages.SerialAttributesTooMany);
        }
        else if (attributes.Count > 0)
        {
            var known = (await queries.GetSerialAttributesAsync(ct)).Select(a => a.Id).ToHashSet(StringComparer.Ordinal);
            foreach (var attribute in attributes.Where(a => !known.Contains(a)))
            {
                errors.Add(nameof(IAutomatedReportRequest.AppAttributes), Format(ErrorMessages.SerialAttributeInvalid, attribute));
            }
        }

        CheckFlag(errors, nameof(IAutomatedReportRequest.ExcelFriendly), request.ExcelFriendly);
    }

    public static async Task CheckLookupAsync(
        FieldErrors errors, string field, int? value, string groupName, IAutomatedReportQueries queries, CancellationToken ct)
    {
        if (value is { } chosen && (await queries.GetAppLookupAsync(groupName, ct)).All(option => option.Value != chosen))
        {
            errors.Add(field, ErrorMessages.LookupValueInvalid);
        }
    }

    /// <summary>The legacy check boxes store 0 or 1.</summary>
    public static void CheckFlag(FieldErrors errors, string field, int? value)
    {
        if (value is not null and not 0 and not 1)
        {
            errors.Add(field, ErrorMessages.FlagZeroOrOne);
        }
    }

    public static IReadOnlyList<string> SplitList(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split(ListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>"a, b,,a" becomes "a,b"; nothing left becomes null.</summary>
    public static string? JoinList(string? value, bool upper)
    {
        var items = SplitList(value)
            .Select(item => upper ? item.ToUpperInvariant() : item)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return items.Count == 0 ? null : string.Join(ListSeparator, items);
    }

    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static string? Upper(string? value) => Clean(value)?.ToUpperInvariant();

    public static string Format(string message, params object[] values) => string.Format(CultureInfo.CurrentCulture, message, values);

    /// <summary>Legacy rule: every non-blank address of the ';' separated list must be an e-mail address.</summary>
    internal static void CheckEmails(FieldErrors errors, string field, string? value)
    {
        if (value is null)
        {
            return;
        }

        foreach (var address in value.Split(EmailSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!IsEmail(address))
            {
                errors.Add(field, Format(ErrorMessages.InvalidEmailAddress, address));
            }
        }
    }
}
