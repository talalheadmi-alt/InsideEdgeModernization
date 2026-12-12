using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.AutomatedReports.Queries;

/// <summary>
/// Read-only LINQ queries of the Client Inventory / Client Receiving report screens (legacy component queries) over
/// the legacy client, client_contract, subclient, app_attribute, app_attribute_template and app_lookup tables.
/// </summary>
public sealed class AutomatedReportQueries(AppDbContext context) : IAutomatedReportQueries
{
    /// <summary>The size of app_lookup.group_name (varchar(20)).</summary>
    private const int GroupNameLength = 20;

    public async Task<IReadOnlyList<ReportClientOption>> GetClientsAsync(CancellationToken ct = default) =>
        await context.Set<Client>()
            .AsNoTracking()
            .OrderBy(c => c.ClientName)
            .ThenBy(c => c.ClientId)
            .Select(c => new ReportClientOption(c.ClientId, c.ClientName.TrimEnd(), c.ActiveIndicator.TrimEnd()))
            .ToListAsync(ct);

    public Task<bool> ClientExistsAsync(int clientId, CancellationToken ct = default) =>
        context.Set<Client>().AnyAsync(c => c.ClientId == clientId, ct);

    public async Task<IReadOnlyList<ReportContractOption>> GetActiveContractsAsync(int clientId, CancellationToken ct = default) =>
        await context.Set<ClientContract>()
            .AsNoTracking()
            .Where(c => c.ClientId == clientId && c.EndDate > DateTime.Now)
            .OrderBy(c => c.ContractCode)
            .Select(c => new ReportContractOption(c.ClientId, c.ContractCode.TrimEnd(), c.ContractName, c.EndDate))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<string>> GetContractCodesAsync(int clientId, CancellationToken ct = default) =>
        await context.Set<ClientContract>()
            .AsNoTracking()
            .Where(c => c.ClientId == clientId)
            .Select(c => c.ContractCode.TrimEnd())
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ReportSubclientOption>> GetActiveSubclientsAsync(int clientId, CancellationToken ct = default) =>
        await context.Set<Subclient>()
            .AsNoTracking()
            .Where(s => s.ClientId == clientId && s.ActiveIndicator == "Y")
            .OrderBy(s => s.SubclientId)
            .Select(s => new ReportSubclientOption(s.SubclientId, s.SubclientName.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<int>> GetSubclientIdsAsync(int clientId, CancellationToken ct = default) =>
        await context.Set<Subclient>()
            .AsNoTracking()
            .Where(s => s.ClientId == clientId)
            .Select(s => s.SubclientId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<SerialAttributeOption>> GetSerialAttributesAsync(CancellationToken ct = default) =>
        await (
            from attribute in context.Set<AppAttribute>().AsNoTracking()
            join template in context.Set<AppAttributeTemplate>().AsNoTracking() on attribute.TemplateId equals template.TemplateId
            where template.TableName == "prod_ser_attribute" && attribute.ActiveIndicator == "Y" && template.ActiveIndicator == "Y"
            orderby template.SequenceNumber, attribute.SequenceNumber
            select new SerialAttributeOption(
                attribute.TemplateId.ToString() + "-" + attribute.AttributeId.ToString(),
                template.TemplateName.TrimEnd() + " - " + attribute.AttributeName.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<AppLookupOption>> GetAppLookupAsync(string groupName, CancellationToken ct = default)
    {
        // The varchar(20) parameter would be truncated; the column can only equal a longer value up to trailing spaces.
        if (groupName is null || groupName.TrimEnd(' ').Length > GroupNameLength)
            return [];

        var group = groupName.TrimEnd(' ');
        var rows = await context.Set<AppLookup>()
            .AsNoTracking()
            .Where(l => l.GroupName == group)
            .OrderBy(l => l.SequenceNumber)
            .Select(l => new { l.LookupValue, Label = (l.LookupDescription ?? "").TrimEnd() })
            .ToListAsync(ct);

        // TRY_CAST(lookup_val AS int) has no EF translation: the group's rows are converted here with the same rules.
        var options = new List<AppLookupOption>(rows.Count);
        foreach (var row in rows)
        {
            if (TryCastToInt(row.LookupValue) is { } value)
                options.Add(new AppLookupOption(value, row.Label));
        }

        return options;
    }

    /// <summary>
    /// SQL Server TRY_CAST(varchar AS int): surrounding spaces ignored, one optional sign followed by optional spaces,
    /// then ASCII digits only (none gives 0), within the int range; anything else is NULL.
    /// </summary>
    private static int? TryCastToInt(string? text)
    {
        if (text is null)
            return null;

        var value = text.Trim(' ');
        var index = 0;
        var negative = false;
        if (index < value.Length && (value[index] == '+' || value[index] == '-'))
        {
            negative = value[index] == '-';
            index++;
            while (index < value.Length && value[index] == ' ')
                index++;
        }

        long number = 0;
        for (; index < value.Length; index++)
        {
            var character = value[index];
            if (character is < '0' or > '9')
                return null;

            number = (number * 10) + (character - '0');
            if (number > 2147483648L)
                return null;
        }

        number = negative ? -number : number;
        return number is < int.MinValue or > int.MaxValue ? null : (int)number;
    }
}
