using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Persistence;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.UnitTests.Application.Utilities;

/// <summary>In-memory stand-ins for the Utilities queries, stores and carrier trackers. Nothing touches SQL Server or a carrier.</summary>
internal sealed class FakeInvoiceExportStore : IInvoiceExportStore
{
    public List<bool> Exports { get; } = [];

    public Task ExportAsync(bool exportAll, CancellationToken ct = default)
    {
        Exports.Add(exportAll);
        return Task.CompletedTask;
    }
}

internal sealed class FakeLaborCommentDb : ILaborCommentQueries, ILaborCommentStore
{
    public HashSet<int> Stale { get; } = [];

    public List<(int Ticket, byte[]? RowVersion, string Type, string Comment, int User)> Updated { get; } = [];

    public (int ClientId, string Contract, string ServiceType, string Status, string CommentType)? LastTicketSearch { get; private set; }

    public (int ClientId, string Contract)? LastServiceTypeSearch { get; private set; }

    public List<UtilityCodeOption> Statuses { get; } = [new("A", "ASSIGNED"), new("O", "OPEN")];

    public Task<IReadOnlyList<UtilityCodeOption>> GetStatusesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<UtilityCodeOption>>(Statuses);

    public Task<IReadOnlyList<UtilityCodeOption>> GetServiceTypesAsync(int clientId, string contractCode, CancellationToken ct = default)
    {
        LastServiceTypeSearch = (clientId, contractCode);
        return Task.FromResult<IReadOnlyList<UtilityCodeOption>>([new("INS", "INSTALL")]);
    }

    public Task<IReadOnlyList<LaborCommentTicketDto>> GetTicketsAsync(
        int clientId, string contractCode, string serviceTypeCode, string statusCode, string commentTypeCode, CancellationToken ct = default)
    {
        LastTicketSearch = (clientId, contractCode, serviceTypeCode, statusCode, commentTypeCode);
        return Task.FromResult<IReadOnlyList<LaborCommentTicketDto>>([]);
    }

    public Task<bool> UpdateCommentAsync(int ticketNumber, byte[]? rowVersion, string commentTypeCode, string comment, int userId, CancellationToken ct = default)
    {
        if (Stale.Contains(ticketNumber))
        {
            return Task.FromResult(false);
        }

        Updated.Add((ticketNumber, rowVersion, commentTypeCode, comment, userId));
        return Task.FromResult(true);
    }
}

internal sealed class FakePayrollDb : IPayrollExportQueries
{
    public List<PayrollPeriodDto> Periods { get; } = [];

    public List<PayrollRowDto> Locked { get; } = [];

    public List<PayrollRowDto> NotLocked { get; } = [];

    public List<DateTime> DatesRead { get; } = [];

    public int? LastYear { get; private set; }

    public Task<IReadOnlyList<PayrollPeriodDto>> GetPeriodsAsync(int? year, CancellationToken ct = default)
    {
        LastYear = year;
        return Task.FromResult<IReadOnlyList<PayrollPeriodDto>>(Periods.Where(p => year is null || p.W2Year == year).OrderByDescending(p => p.PayDate).ToList());
    }

    public Task<IReadOnlyList<PayrollRowDto>> GetLockedAsync(DateTime payrollDate, CancellationToken ct = default)
    {
        DatesRead.Add(payrollDate);
        return Task.FromResult<IReadOnlyList<PayrollRowDto>>(Locked.ToList());
    }

    public Task<IReadOnlyList<PayrollRowDto>> GetNotLockedAsync(DateTime payrollDate, CancellationToken ct = default)
    {
        DatesRead.Add(payrollDate);
        return Task.FromResult<IReadOnlyList<PayrollRowDto>>(NotLocked.ToList());
    }
}

/// <summary>One form level for every menu; no operation permissions.</summary>
internal sealed class FakeFormPermissions(PermissionLevel level) : IPermissionService
{
    public Task<UserPermissions> GetAsync(int employeeId, CancellationToken ct = default) => Task.FromResult(UserPermissions.Empty);

    public Task<PermissionLevel> GetFormLevelAsync(int employeeId, string menuName, CancellationToken ct = default) => Task.FromResult(level);

    public Task<PermissionLevel> GetOperationLevelAsync(int employeeId, string menuName, string operationName, CancellationToken ct = default) =>
        Task.FromResult(PermissionLevel.None);
}

/// <summary>
/// emp_quota_* and the commission procedures in memory. Each employee has one summary per month; credits, earlier
/// months and quotas are per employee.
/// </summary>
internal sealed class FakeCommissionDb : ISalesCommissionQueries, ISalesCommissionStore
{
    public Dictionary<int, CommissionEmployeeDto> Employees { get; } = [];

    public Dictionary<int, decimal> QuotaAmounts { get; } = [];

    public Dictionary<int, (decimal Commission, decimal QuotaAttained)> EarnedBefore { get; } = [];

    public Dictionary<int, CommissionCredits> Credits { get; } = [];

    public Dictionary<int, IReadOnlyList<QuotaPercentageBand>> Bands { get; } = [];

    public Dictionary<int, CommissionSummary> Summaries { get; } = [];

    public CommissionPeriodDto? OpenPeriod { get; set; }

    public ProductMarginRetirement? Margin { get; set; }

    public List<decimal> MarginsAsked { get; } = [];

    public List<(int Employee, int Year, int Month)> SummaryCalls { get; } = [];

    public List<(DateTime Date, int Employee)> QuotaDates { get; } = [];

    public List<(CommissionValues Values, int User)> Saved { get; } = [];

    public (int Employee, int Year, int From, int To)? ReportCall { get; private set; }

    public Task<CommissionEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult(Employees.GetValueOrDefault(employeeId));

    public Task<CommissionPeriodDto?> GetFirstOpenPeriodAsync(CancellationToken ct = default) => Task.FromResult(OpenPeriod);

    /// <summary>Employee 0 lists every employee with a summary, like the procedure's second result set.</summary>
    public Task<(IReadOnlyList<CommissionSummary> Summaries, IReadOnlyList<int> EmployeeIds)> GetSummariesAsync(
        int employeeId, int year, int month, CancellationToken ct = default)
    {
        SummaryCalls.Add((employeeId, year, month));
        var rows = Summaries.Values.Where(s => employeeId == 0 || s.EmployeeId == employeeId).ToList();
        IReadOnlyList<int> ids = employeeId == 0 ? rows.Select(s => s.EmployeeId).ToList() : [employeeId];
        return Task.FromResult<(IReadOnlyList<CommissionSummary>, IReadOnlyList<int>)>((rows, ids));
    }

    public Task<decimal> GetQuotaAmountAsync(int employeeId, DateTime effectiveDate, CancellationToken ct = default)
    {
        QuotaDates.Add((effectiveDate, employeeId));
        return Task.FromResult(QuotaAmounts.GetValueOrDefault(employeeId));
    }

    public Task<(decimal Commission, decimal QuotaAttained)> GetEarnedBeforeAsync(int employeeId, int year, int month, CancellationToken ct = default) =>
        Task.FromResult(EarnedBefore.GetValueOrDefault(employeeId));

    public Task<CommissionCredits?> GetCreditsAsync(int employeeId, int year, int month, CancellationToken ct = default) =>
        Task.FromResult(Credits.GetValueOrDefault(employeeId));

    public Task<ProductMarginRetirement?> GetProductMarginRetirementAsync(decimal margin, CancellationToken ct = default)
    {
        MarginsAsked.Add(margin);
        return Task.FromResult(Margin);
    }

    public Task<IReadOnlyList<QuotaPercentageBand>> GetQuotaPercentagesAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult(Bands.GetValueOrDefault(employeeId) ?? []);

    public Task SaveAsync(CommissionValues values, int userId, CancellationToken ct = default)
    {
        Saved.Add((values, userId));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<CommissionRowDto>> GetCommissionAsync(int employeeId, int year, int fromMonth, int toMonth, CancellationToken ct = default)
    {
        ReportCall = (employeeId, year, fromMonth, toMonth);
        return Task.FromResult<IReadOnlyList<CommissionRowDto>>(
            [new CommissionRowDto(employeeId, "DOE, JOHN", year, fromMonth, 0, 0, 0, 0, 0, 0, 0, 0)]);
    }
}

/// <summary>Cherwell client 15 / "C-15" with configurable status and type assignments.</summary>
internal sealed class FakeClientLookups : IClientSiteLookupQueries
{
    public const int ClientId = 15;
    public const string ClientUid = "C-15";

    public List<SiteLookupCodeDto> Statuses { get; } = [new("A", "ACTIVE", "N"), new("N", "NEW", "N")];

    public List<SiteLookupCodeDto> Types { get; } = [new("STE", "SITE", "N"), new("WH", "WAREHOUSE", "N")];

    public Task<IReadOnlyList<CherwellClientOption>> GetCherwellClientsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<CherwellClientOption>>([new(ClientId, ClientUid, "CLIENT", "C")]);

    public Task<CherwellClientOption?> FindCherwellClientAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        Task.FromResult(clientId == ClientId && clientUid == ClientUid ? new CherwellClientOption(ClientId, ClientUid, "CLIENT", "C") : null);

    public Task<IReadOnlyList<SiteLookupCodeDto>> GetSiteStatusesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SiteLookupCodeDto>>([]);

    public Task<IReadOnlyList<SiteLookupCodeDto>> GetSiteTypesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SiteLookupCodeDto>>([]);

    public Task<IReadOnlyList<SiteLookupCodeDto>> GetClientStatusesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SiteLookupCodeDto>>(Statuses);

    public Task<IReadOnlyList<SiteLookupCodeDto>> GetClientTypesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SiteLookupCodeDto>>(Types);
}

internal sealed class FakeSiteUtilityDb : ISiteUtilityQueries, ISiteUtilityStore
{
    public List<SiteUtilityRowDto> Sites { get; } = [];

    public HashSet<int> Locked { get; } = [];

    public HashSet<int> Addable { get; } = [];

    public List<(IReadOnlyList<SiteUtilityRowDto> Rows, int User)> Saves { get; } = [];

    public static SiteUtilityRowDto Site(int id, string? store = null, string? code = null, bool updated = false, bool clientUpdated = false, bool added = false) =>
        new()
        {
            SiteId = id,
            SiteName = "SITE " + id,
            StoreNumber = store,
            CustomerSiteCode = code,
            SiteUpdated = updated,
            SiteClientUpdated = clientUpdated,
            NewSiteClient = added,
        };

    public Task<IReadOnlyList<SiteUtilityRowDto>> GetSitesAsync(string clientUid, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SiteUtilityRowDto>>(Sites.ToList());

    public Task<SiteUtilityRowDto?> GetSiteToAddAsync(int siteId, CancellationToken ct = default) =>
        Task.FromResult<SiteUtilityRowDto?>(Site(siteId));

    public Task<bool> CanAddAsync(int siteId, CancellationToken ct = default) => Task.FromResult(Addable.Contains(siteId));

    public Task<IReadOnlyList<int>> GetClientSiteIdsAsync(string clientUid, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<int>>(Sites.Select(s => s.SiteId).ToList());

    public Task<IReadOnlyList<int>> GetLockedSiteIdsAsync(IReadOnlyCollection<int> siteIds, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<int>>(siteIds.Where(Locked.Contains).ToList());

    public Task<IReadOnlyList<UtilityCodeOption>> GetZonesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<UtilityCodeOption>>([new("1", "NORTH")]);

    public Task<IReadOnlyList<UtilityCodeOption>> GetCountriesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<UtilityCodeOption>>([new("USA", "UNITED STATES")]);

    public Task SaveAsync(IReadOnlyList<SiteUtilityRowDto> rows, int userId, CancellationToken ct = default)
    {
        Saves.Add((rows, userId));
        return Task.CompletedTask;
    }
}

/// <summary>usp_track_get_ticket_airbills rows and the saved replies in memory.</summary>
internal sealed class FakeTrackingDb : IShipmentTrackingQueries, IShipmentTrackingStore
{
    public List<ShipmentTrackingRowDto> Rows { get; } = [];

    public List<(string Carrier, DateTime From, DateTime To, int Ticket, int Client, string Contract, bool Automatic)> Searches { get; } = [];

    public List<(string Carrier, int Ticket, string TrackingNumber, TrackingResult Result, int User)> Saved { get; } = [];

    /// <summary>The @error_message the procedure returns for an airbill.</summary>
    public Dictionary<string, string> SaveErrors { get; } = [];

    public static ShipmentTrackingRowDto Row(int ticket, string trackingNumber, string trackIt = "YES", string? carrier = "FED") =>
        new(1000 + ticket, ticket, "CLIENT", "ABC", "SITE", "100", null, "DALLAS", trackingNumber, "FX1", "FEDEX OVERNIGHT",
            new DateTime(2026, 3, 1), "IN TRANSIT", trackIt, null, null, null, null, null, null, null, carrier);

    public Task<IReadOnlyList<ShipmentTrackingRowDto>> SearchAsync(
        string carrierCode, DateTime fromDate, DateTime toDate, int ticketNumber, int clientId, string contractCode, bool automatic, CancellationToken ct = default)
    {
        Searches.Add((carrierCode, fromDate, toDate, ticketNumber, clientId, contractCode, automatic));
        return Task.FromResult<IReadOnlyList<ShipmentTrackingRowDto>>(Rows.ToList());
    }

    public Task<string?> SaveTrackingAsync(string carrierCode, int ticketNumber, string trackingNumber, TrackingResult result, int userId, CancellationToken ct = default)
    {
        Saved.Add((carrierCode, ticketNumber, trackingNumber, result, userId));
        return Task.FromResult(SaveErrors.GetValueOrDefault(trackingNumber));
    }
}

/// <summary>A carrier that answers from a table, or throws for the numbers in <see cref="Unreachable"/>.</summary>
internal sealed class FakeTracker(string carrier, bool configured = true) : IShipmentTracker
{
    public string Carrier => carrier;

    public bool IsConfigured => configured;

    public HashSet<string> Unreachable { get; } = [];

    public Dictionary<string, TrackingResult> Replies { get; } = [];

    public List<(string Number, string? Reference)> Calls { get; } = [];

    public Task<TrackingResult> TrackAsync(string trackingNumber, string? reference = null, CancellationToken ct = default)
    {
        lock (Calls)
        {
            Calls.Add((trackingNumber, reference));
        }

        if (Unreachable.Contains(trackingNumber))
        {
            throw new HttpRequestException("connection refused");
        }

        return Task.FromResult(Replies.GetValueOrDefault(trackingNumber)
            ?? new TrackingResult(trackingNumber, carrier, "IN TRANSIT", null, null, []) { StatusCode = "IT" });
    }
}

/// <summary>The employee last-name search: every employee whose last name starts with the text, active or not.</summary>
internal sealed class FakeEmployeeSearch : IEmployeeSearchQueries
{
    public List<EmployeeSearchResult> Employees { get; } =
    [
        new(7, "DOE", "JOHN", "SALES", "Y", "NORTH"),
        new(8, "DOLE", "JANE", "SALES", "N", "NORTH"),
        new(9, "SMITH", "ANN", "TECH", "Y", "SOUTH"),
    ];

    public string? LastPrefix { get; private set; }

    public Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default)
    {
        LastPrefix = lastNamePrefix;
        return Task.FromResult<IReadOnlyList<EmployeeSearchResult>>(
            Employees.Where(e => e.LastName.StartsWith(lastNamePrefix, StringComparison.OrdinalIgnoreCase)).ToList());
    }

    public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EmployeeTypeOption>>([]);

    public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RegionOption>>([]);

    public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DispatchZoneOption>>([]);
}
