using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.SharedKernel.Results;
namespace Acuative.InsideEdge.Application.Setup.Administration.Services;

/// <summary>
/// Business Data Maintenance (legacy Utilities\XmlMaintenance.cs). Save checks only the rows of the saved root: an empty
/// Display Member or Value Member is rejected with the legacy text and the 0-based row index; Seq Num and Comment are not
/// validated. Values are stored as sent (null becomes empty). No concurrency check: the last writer wins.
/// </summary>
public sealed class BusinessDataService(IBusinessDataStore store) : IBusinessDataService
{
    public const string NameField = "name";

    public async Task<IReadOnlyList<BusinessDataRootDto>> GetRootsAsync(CancellationToken ct = default) =>
        (await store.ReadAllAsync(ct)).Select(root => new BusinessDataRootDto(root.Name, root.Rows.Count)).ToList();

    public async Task<Result<BusinessDataRootDetailDto>> GetRootAsync(string name, CancellationToken ct = default)
    {
        var root = await FindAsync(name, ct);
        return root is null ? GenericErrors.NotFound : root;
    }

    public async Task<Result<BusinessDataRootDetailDto>> SaveRootAsync(
        string name, SaveBusinessDataRootRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var trimmed = (name ?? string.Empty).Trim();
        var errors = new FieldErrors();
        if (!IsElementName(trimmed))
        {
            errors.Add(NameField, ErrorMessages.BusinessDataRootNameInvalid);
        }

        var rows = (request.Rows ?? [])
            .Select(row => new BusinessDataRowDto(row?.SequenceNumber ?? string.Empty, row?.DisplayMember ?? string.Empty, row?.ValueMember ?? string.Empty, row?.Comment ?? string.Empty))
            .ToList();
        for (var index = 0; index < rows.Count; index++)
        {
            if (string.IsNullOrWhiteSpace(rows[index].DisplayMember))
            {
                errors.Add($"rows[{index}].displayMember", string.Format(CultureInfo.CurrentCulture, ErrorMessages.BusinessDataDisplayRequired, index));
            }

            if (string.IsNullOrWhiteSpace(rows[index].ValueMember))
            {
                errors.Add($"rows[{index}].valueMember", string.Format(CultureInfo.CurrentCulture, ErrorMessages.BusinessDataValueRequired, index));
            }
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        await store.ReplaceRootAsync(trimmed, rows, ct);
        return await FindAsync(trimmed, ct) ?? new BusinessDataRootDetailDto(trimmed, []);
    }

    private async Task<BusinessDataRootDetailDto?> FindAsync(string name, CancellationToken ct)
    {
        var trimmed = (name ?? string.Empty).Trim();
        return (await store.ReadAllAsync(ct)).FirstOrDefault(root => string.Equals(root.Name, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsElementName(string value) =>
        value.Length > 0
        && !value.StartsWith("xml", StringComparison.OrdinalIgnoreCase)
        && (char.IsAsciiLetter(value[0]) || value[0] == '_')
        && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.');
}
