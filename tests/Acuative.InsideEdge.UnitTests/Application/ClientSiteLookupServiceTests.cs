using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Persistence;
using Acuative.InsideEdge.Application.Setup.Sites.Services;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Acuative.InsideEdge.Domain.Setup.Sites;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Legacy ClientSiteInfo: replace the code lists of a Cherwell client and move its default (usp_i_d_client_site_*).</summary>
public sealed class ClientSiteLookupServiceTests
{
    private const int ClientId = 19;
    private const string Uid = "19-ATTS106";
    private readonly FakeSiteQueries _queries = new();
    private readonly ListRepository<ClientSiteStatus> _statuses = new();
    private readonly ListRepository<ClientSiteType> _types = new();
    private readonly MultiUnitOfWork _unitOfWork;
    private readonly ClientSiteLookupService _service;

    public ClientSiteLookupServiceTests()
    {
        _unitOfWork = new MultiUnitOfWork(_statuses, _types);
        _service = new ClientSiteLookupService(_unitOfWork, _queries);
        // Padded char(3) codes, as EF reads them.
        _statuses.Rows.Add(new ClientSiteStatus { ClientId = ClientId, ClientUid = Uid, StatusCd = "N  ", StatusTypeInd = "SITE ", DefaultInd = "Y" });
        _statuses.Rows.Add(new ClientSiteStatus { ClientId = ClientId, ClientUid = Uid, StatusCd = "CR ", StatusTypeInd = "SITE ", DefaultInd = "N" });
        _statuses.Rows.Add(new ClientSiteStatus { ClientId = 99, ClientUid = "99-X", StatusCd = "N  ", StatusTypeInd = "SITE ", DefaultInd = "Y" });
    }

    private static SaveClientSiteLookupsRequest Statuses(string? defaultCode, params string[] codes) =>
        new() { Statuses = new SaveClientSiteCodesRequest { Codes = codes, DefaultCode = defaultCode } };

    [Fact]
    public async Task Get_splits_assigned_and_available_codes()
    {
        var result = await _service.GetAsync(ClientId, Uid);

        Assert.True(result.IsSuccess);
        Assert.Equal(["N"], result.Value.Statuses.Select(s => s.Code));
        Assert.Equal(["CR", "W"], result.Value.AvailableStatuses.Select(s => s.Code));
        Assert.Equal(["T1", "T2"], result.Value.AvailableTypes.Select(s => s.Code));
    }

    [Fact]
    public async Task An_unknown_cherwell_client_is_not_found()
    {
        Assert.Equal("record.not_found", (await _service.GetAsync(5, "5-X")).Error.Code);
        Assert.Equal("record.not_found", (await _service.SaveAsync(5, "5-X", Statuses(null))).Error.Code);
    }

    [Fact]
    public async Task Save_deletes_codes_left_out_adds_new_ones_and_moves_the_default()
    {
        var result = await _service.SaveAsync(ClientId, Uid, Statuses("w", "n", "W"));

        Assert.True(result.IsSuccess);
        var mine = _statuses.Rows.Where(r => r.ClientId == ClientId).OrderBy(r => r.StatusCd).ToList();
        Assert.Equal(["N  ", "W"], mine.Select(r => r.StatusCd));
        Assert.Equal(["N", "Y"], mine.Select(r => r.DefaultInd));
        var added = mine.Single(r => r.StatusCd == "W");
        Assert.Equal(("SITE", "Y"), (added.StatusTypeInd, added.ActiveInd));
        Assert.Equal("CR ", Assert.Single(_statuses.Removed).StatusCd);
        Assert.Equal("Y", _statuses.Rows.Single(r => r.ClientId == 99).DefaultInd);
        Assert.Equal((1, 1), (_unitOfWork.Saves, _unitOfWork.Transactions));
    }

    [Fact]
    public async Task A_list_with_codes_needs_a_default_that_is_one_of_them()
    {
        var none = await _service.SaveAsync(ClientId, Uid, Statuses(null, "N"));
        Assert.Equal(["Select a default Site Status."], none.Error.ValidationErrors!["Statuses"]);

        var other = await _service.SaveAsync(ClientId, Uid, new SaveClientSiteLookupsRequest
        {
            Types = new SaveClientSiteCodesRequest { Codes = ["T1"], DefaultCode = "T2" }
        });
        Assert.Equal(["The default Site Type must be one of the selected codes."], other.Error.ValidationErrors!["Types"]);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Only_active_codes_can_be_assigned()
    {
        var result = await _service.SaveAsync(ClientId, Uid, Statuses("N", "N", "TC"));

        Assert.Equal(["TC is not an active Site Status."], result.Error.ValidationErrors!["Statuses"]);
    }

    [Fact]
    public async Task An_empty_list_removes_every_code_and_a_list_left_out_is_not_touched()
    {
        var result = await _service.SaveAsync(ClientId, Uid, new SaveClientSiteLookupsRequest
        {
            Statuses = new SaveClientSiteCodesRequest { Codes = [] },
            Types = new SaveClientSiteCodesRequest { Codes = ["T2"], DefaultCode = "T2" }
        });

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(_statuses.Rows, r => r.ClientId == ClientId);
        var type = Assert.Single(_types.Rows);
        Assert.Equal(("T2", "Y", "Y"), (type.SiteTypeCd, type.ActiveInd, type.DefaultInd));
    }

    [Fact]
    public async Task A_concurrent_change_is_a_conflict()
    {
        _unitOfWork.SaveException = new ConcurrencyConflictException("changed");

        var result = await _service.SaveAsync(ClientId, Uid, Statuses("N", "N"));

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
    }

    [Fact]
    public void The_menu_opens_the_client_site_lookups_screen()
    {
        Assert.Equal("client-site-lookups", SetupCatalog.RouteForMenu("ClientSiteInfo"));
        Assert.Null(SetupCatalog.FindByMenuName("ClientSiteInfo"));
        Assert.Equal("manufacturers", SetupCatalog.RouteForMenu(" manufacturer "));
        Assert.Equal("trucks", SetupCatalog.RouteForMenu("Trucks"));
        Assert.Equal("business-data", SetupCatalog.RouteForMenu("BusinessData Maintenance"));
        Assert.Null(SetupCatalog.FindByMenuName("BusinessData Maintenance"));
    }

    private sealed class FakeSiteQueries : IClientSiteLookupQueries
    {
        private static readonly SiteLookupCodeDto[] AllStatuses = [new("CR", "CRITICAL", "N"), new("N", "NORMAL", "N"), new("W", "WATCH", "N")];
        private static readonly SiteLookupCodeDto[] AllTypes = [new("T1", "TIER 1", "N"), new("T2", "TIER 2", "N")];

        public Task<IReadOnlyList<CherwellClientOption>> GetCherwellClientsAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CherwellClientOption>>([new(ClientId, Uid, "AT&T", "ATT")]);

        public Task<CherwellClientOption?> FindCherwellClientAsync(int clientId, string clientUid, CancellationToken ct = default) =>
            Task.FromResult(clientId == ClientId && clientUid == Uid ? new CherwellClientOption(ClientId, Uid, "AT&T", "ATT") : null);

        public Task<IReadOnlyList<SiteLookupCodeDto>> GetSiteStatusesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<SiteLookupCodeDto>>(AllStatuses);

        public Task<IReadOnlyList<SiteLookupCodeDto>> GetSiteTypesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<SiteLookupCodeDto>>(AllTypes);

        // Like usp_get_client_site_status_exclusive, only N is an active assignment here (CR is assigned but its
        // assignment is inactive in this fixture).
        public Task<IReadOnlyList<SiteLookupCodeDto>> GetClientStatusesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<SiteLookupCodeDto>>([new("N", "NORMAL", "Y")]);

        public Task<IReadOnlyList<SiteLookupCodeDto>> GetClientTypesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<SiteLookupCodeDto>>([]);
    }
}
