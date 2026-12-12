using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Application.Setup.Labor.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Services;
using Acuative.InsideEdge.Application.Setup.Labor.Validators;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.Domain.Setup.Labor;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Field validation, legacy normalisation, the save checks and the search of the Labor Codes screen.</summary>
public sealed class LaborCodeServiceTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];
    private readonly FakeLaborCodeDb _db = new();
    private readonly FakeOperationPermissions _permissions = new();
    private readonly StubRepository<LaborCode> _repository = new() { KeyGenerated = false };
    private readonly StubUnitOfWork<LaborCode> _unitOfWork;
    private readonly LaborCodeService _service;

    public LaborCodeServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _unitOfWork = new StubUnitOfWork<LaborCode>(_repository);
        _service = new LaborCodeService(
            _unitOfWork, new StubReadRepository<LaborCode>(), new CreateLaborCodeRequestValidator(), new UpdateLaborCodeRequestValidator(),
            _db, _permissions, new FakeCurrentUser(42));
    }

    private static CreateLaborCodeRequest Valid() => new()
    {
        LaborCd = "  t-install-01 ",
        LaborDesc = " install a router ",
        LaborTypeCd = "srv",
        LaborClassCd = "in",
        TaxCdType = "install-no-hdw-sale",
    };

    private static UpdateLaborCodeRequest ValidUpdate() => new()
    {
        LaborDesc = "INSTALL A ROUTER",
        LaborTypeCd = "SRV",
        LaborClassCd = "IN",
        TaxCdType = "INSTALL-NO-HDW-SALE",
        ListPrice = 150m,
        Etc = 1.5m,
        NumOfTrips = 1,
        CommonInd = "N",
        RestrictedInd = "N",
        ActiveInd = "Y",
        RowVersion = Version,
    };

    private static LaborCode Stored() => new()
    {
        LaborCd = "T-INSTALL-01",
        LaborTypeCd = "SRV",
        LaborDesc = "INSTALL",
        LaborClassCd = "IN ",
        TaxCdType = "INSTALL-NO-HDW-SALE",
        ActiveInd = "Y",
        CommonInd = "Y",
        RestrictedInd = "Y",
        RowVersion = Version,
    };

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    [Fact]
    public async Task The_yellow_required_fields_are_reported_with_the_legacy_captions()
    {
        var result = await _service.CreateAsync(new CreateLaborCodeRequest { LaborDesc = " " });

        Assert.Equal(["Labor Code is required."], Errors(result, "LaborCd"));
        Assert.Equal(["Labor Description is required."], Errors(result, "LaborDesc"));
        Assert.Equal(["Tax Code is required."], Errors(result, "TaxCdType"));
        Assert.Equal(["Labor Type Code is required."], Errors(result, "LaborTypeCd"));
        Assert.Equal(["Labor Class Code is required."], Errors(result, "LaborClassCd"));
        Assert.Equal(5, result.Error.ValidationErrors!.Count);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task A_new_code_is_saved_like_the_legacy_screen()
    {
        var result = await _service.CreateAsync(Valid());

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join(" ", result.Error.ValidationErrors?.SelectMany(e => e.Value) ?? [result.Error.Message]) : null);
        var saved = Assert.Single(_repository.Added);
        Assert.Equal("T-INSTALL-01", saved.LaborCd);
        Assert.Equal("INSTALL A ROUTER", saved.LaborDesc);
        Assert.Equal("SRV", saved.LaborTypeCd);
        Assert.Equal("IN", saved.LaborClassCd);
        Assert.Equal("INSTALL-NO-HDW-SALE", saved.TaxCdType);
        Assert.Equal(0m, saved.ListPrice);
        Assert.Equal(0m, saved.Etc);
        Assert.Equal((short)0, saved.NumOfTrips);
        Assert.Null(saved.Comments);
        Assert.Equal("Y", saved.ActiveInd);
        Assert.Equal("N", saved.CommonInd);
        Assert.Equal("N", saved.RestrictedInd);
        Assert.Equal(["T-INSTALL-01"], _db.ExistenceChecks);
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Comments_and_flags_are_saved_as_entered()
    {
        var request = Valid();
        request.Comments = "  Call the site first.  ";
        request.CommonInd = "y";
        request.RestrictedInd = "Y";
        request.ActiveInd = "n";
        request.ListPrice = 1234567.89m;
        request.Etc = 999.99m;
        request.NumOfTrips = 99;

        var result = await _service.CreateAsync(request);

        Assert.True(result.IsSuccess);
        var saved = Assert.Single(_repository.Added);
        Assert.Equal("Call the site first.", saved.Comments);
        Assert.Equal(("Y", "Y", "N"), (saved.CommonInd, saved.RestrictedInd, saved.ActiveInd));
        Assert.Equal((1234567.89m, 999.99m, (short)99), (saved.ListPrice, saved.Etc, saved.NumOfTrips));
    }

    [Theory]
    [InlineData("T-T&T")]
    [InlineData("T-BFM-2ND/3RD DAY")]
    [InlineData("CABLE-25'")]
    [InlineData("UPGRADE+")]
    public async Task A_new_code_has_no_legacy_special_character(string code)
    {
        var request = Valid();
        request.LaborCd = code;

        var result = await _service.CreateAsync(request);

        Assert.Equal(["A labor code can contain only letters, digits, spaces, hyphens (-), periods (.) and underscores (_)."], Errors(result, "LaborCd"));
    }

    [Fact]
    public async Task Codes_and_descriptions_keep_the_column_sizes()
    {
        var request = Valid();
        request.LaborCd = new string('A', 25);
        request.LaborDesc = new string('B', 81);
        request.Comments = new string('C', 256);

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Use at most 24 characters."], Errors(result, "LaborCd"));
        Assert.Equal(["Use at most 80 characters."], Errors(result, "LaborDesc"));
        Assert.Equal(["Use at most 255 characters."], Errors(result, "Comments"));
    }

    [Fact]
    public async Task A_description_has_no_angle_brackets()
    {
        var request = Valid();
        request.LaborDesc = "INSTALL <ROUTER>";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["A labor description cannot contain the characters < or >."], Errors(result, "LaborDesc"));
    }

    [Theory]
    [InlineData(-0.01, 0, 0, "ListPrice")]
    [InlineData(12345678, 0, 0, "ListPrice")]
    [InlineData(1.005, 0, 0, "ListPrice")]
    [InlineData(0, 1000, 0, "Etc")]
    [InlineData(0, -1, 0, "Etc")]
    [InlineData(0, 0.125, 0, "Etc")]
    [InlineData(0, 0, 100, "NumOfTrips")]
    [InlineData(0, 0, -1, "NumOfTrips")]
    public async Task List_price_etc_and_trips_follow_the_legacy_text_boxes(double listPrice, double etc, int trips, string field)
    {
        var request = Valid();
        request.ListPrice = (decimal)listPrice;
        request.Etc = (decimal)etc;
        request.NumOfTrips = (short)trips;

        var result = await _service.CreateAsync(request);

        var message = Assert.Single(Errors(result, field));
        Assert.StartsWith("Enter a valid", message);
        Assert.Single(result.Error.ValidationErrors!);
    }

    [Fact]
    public async Task An_existing_code_is_refused_with_legacy_message_301()
    {
        _db.Codes.Add("T-INSTALL-01");

        var result = await _service.CreateAsync(Valid());

        Assert.Equal(["This labor code already exists."], Errors(result, "LaborCd"));
        Assert.Empty(_repository.Added);
    }

    [Fact]
    public async Task Inactive_types_classes_and_tax_codes_are_refused()
    {
        var request = Valid();
        request.LaborTypeCd = "EGI";
        request.LaborClassCd = "XX";
        request.TaxCdType = "RETIRED";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Select an active labor type."], Errors(result, "LaborTypeCd"));
        Assert.Equal(["Select an active labor class."], Errors(result, "LaborClassCd"));
        Assert.Equal(["Select an active tax code."], Errors(result, "TaxCdType"));
    }

    [Fact]
    public async Task An_update_keeps_stored_values_that_are_no_longer_active()
    {
        var stored = Stored();
        stored.LaborTypeCd = "EGI";
        _repository.Existing = stored;
        var request = ValidUpdate();
        request.LaborTypeCd = "egi";

        var result = await _service.UpdateAsync(["t-install-01 "], request);

        Assert.True(result.IsSuccess);
        Assert.Equal("EGI", stored.LaborTypeCd);
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task An_update_needs_the_row_version()
    {
        _repository.Existing = Stored();
        var request = ValidUpdate();
        request.RowVersion = null;

        var result = await _service.UpdateAsync(["T-INSTALL-01"], request);

        Assert.True(result.IsFailure);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task An_update_by_another_user_is_a_concurrency_conflict()
    {
        _repository.Existing = Stored();
        _unitOfWork.SaveException = new ConcurrencyConflictException("stale");

        var result = await _service.UpdateAsync(["T-INSTALL-01"], ValidUpdate());

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
    }

    [Fact]
    public async Task An_update_without_the_check_boxes_keeps_them_and_blank_numbers_are_zero()
    {
        var stored = Stored();
        stored.ListPrice = 99m;
        _repository.Existing = stored;
        var request = ValidUpdate();
        request.CommonInd = null;
        request.RestrictedInd = null;
        request.ListPrice = null;
        request.Etc = null;
        request.NumOfTrips = null;
        request.Comments = "   ";

        var result = await _service.UpdateAsync(["T-INSTALL-01"], request);

        Assert.True(result.IsSuccess);
        Assert.Equal(("Y", "Y"), (stored.CommonInd, stored.RestrictedInd));
        Assert.Equal((0m, 0m, (short)0), (stored.ListPrice, stored.Etc, stored.NumOfTrips));
        Assert.Null(stored.Comments);
    }

    [Fact]
    public async Task The_search_uses_the_legacy_modes()
    {
        var byCode = await _service.SearchAsync(new LaborCodeSearch { SearchBy = " CODE ", Text = " t-ins ", PageSize = 25 });
        Assert.True(byCode.IsSuccess);
        Assert.Equal("code", _db.LastSearch!.SearchBy);
        Assert.Equal("t-ins", _db.LastSearch.Text);
        Assert.Null(_db.LastSearch.LaborClassCd);
        Assert.Equal(25, _db.LastSearch.PageSize);

        await _service.SearchAsync(new LaborCodeSearch { SearchBy = "class", Text = "ignored", LaborClassCd = " in " });
        Assert.Equal("class", _db.LastSearch!.SearchBy);
        Assert.Null(_db.LastSearch.Text);
        Assert.Equal("IN", _db.LastSearch.LaborClassCd);

        await _service.SearchAsync(new LaborCodeSearch { SearchBy = "description", Text = "ins", SortBy = "LISTPRICE", Descending = true });
        Assert.Equal("description", _db.LastSearch!.SearchBy);
        Assert.Equal("listPrice", _db.LastSearch.SortBy);
        Assert.True(_db.LastSearch.Descending);
    }

    [Theory]
    [InlineData("site", null, 1, 50)]
    [InlineData("code", "lastUpdateUserName", 1, 50)]
    [InlineData("code", null, 0, 50)]
    [InlineData("code", null, 1, 501)]
    public async Task A_search_outside_the_legacy_modes_is_refused(string mode, string? sortBy, int page, int pageSize)
    {
        var result = await _service.SearchAsync(new LaborCodeSearch { SearchBy = mode, SortBy = sortBy, Page = page, PageSize = pageSize });

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Null(_db.LastSearch);
    }

    [Fact]
    public async Task The_options_are_the_labor_rates_sub_form_permission()
    {
        _permissions.Operations[(LegacyMenus.LaborRatesMenu, LegacyMenus.LaborRatesOperation)] = PermissionLevel.View;

        var options = await _service.GetOptionsAsync();

        Assert.Equal(new LaborCodeScreenOptions("View"), options);
        Assert.Equal([42], _permissions.EmployeesAsked);
    }

    [Fact]
    public async Task Without_a_signed_in_user_there_is_no_labor_rates_permission()
    {
        var service = new LaborCodeService(
            _unitOfWork, new StubReadRepository<LaborCode>(), new CreateLaborCodeRequestValidator(), new UpdateLaborCodeRequestValidator(),
            _db, _permissions, new FakeCurrentUser(null));

        Assert.Equal(new LaborCodeScreenOptions("None"), await service.GetOptionsAsync());
    }
}

/// <summary>In-memory labor codes and the active dropdown values of the form.</summary>
internal sealed class FakeLaborCodeDb : ILaborCodeQueries
{
    public HashSet<string> Codes { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<string> ExistenceChecks { get; } = [];

    public LaborCodeSearch? LastSearch { get; private set; }

    public Task<PagedResult<LaborCodeListItem>> SearchAsync(LaborCodeSearch search, CancellationToken ct = default)
    {
        LastSearch = search;
        return Task.FromResult(new PagedResult<LaborCodeListItem>([], search.Page, search.PageSize, 0));
    }

    public Task<bool> ExistsAsync(string laborCd, CancellationToken ct = default)
    {
        ExistenceChecks.Add(laborCd);
        return Task.FromResult(Codes.Contains(laborCd));
    }

    public Task<IReadOnlyList<LaborCodeOption>> GetActiveLaborTypesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<LaborCodeOption>>([new("SRV", "SERVICE"), new("SUR", "SURCHARGE")]);

    public Task<IReadOnlyList<LaborCodeOption>> GetActiveLaborClassesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<LaborCodeOption>>([new("IN", "INSTALLATION"), new("DE", "DEMARC EXTENSION")]);

    public Task<IReadOnlyList<LaborTaxCodeOption>> GetActiveTaxCodesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<LaborTaxCodeOption>>(
            [new("INSTALL-NO-HDW-SALE", "SI020200", "INSTALLATION (NO HARDWARE SALE)"), new("PROFESSIONAL-SVCS", "SP140000", "PROFESSIONAL SERVICES")]);
}
