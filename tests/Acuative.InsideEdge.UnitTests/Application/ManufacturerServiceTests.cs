using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;
using Acuative.InsideEdge.Application.Setup.Products.Validators;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Products;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Field validation, legacy normalisation and the country rule of the Manufacturer screen.</summary>
public sealed class ManufacturerServiceTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];
    private readonly FakeWarehouseQueries _queries = new();
    private readonly StubRepository<Manufacturer> _repository = new();
    private readonly StubUnitOfWork<Manufacturer> _unitOfWork;
    private readonly ManufacturerService _service;

    public ManufacturerServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _queries.ActiveCountries.Add("US");
        _unitOfWork = new StubUnitOfWork<Manufacturer>(_repository);
        _service = new ManufacturerService(
            _unitOfWork, new StubReadRepository<Manufacturer>(), new CreateManufacturerRequestValidator(), new UpdateManufacturerRequestValidator(), _queries);
    }

    private static CreateManufacturerRequest Valid() => new()
    {
        ManufName = "  tcl technology  ",
        ManufShortName = "tcl",
        ManufAddr1 = "1 main st",
        ManufCity = "irvine",
        ManufState = "ca",
        ManufZip = "92618",
        ManufPhoneNum = " 9495551234 ",
        ManufPhoneExt = "12",
        ManufCountry = "us",
        GlManufCd = "00"
    };

    private static UpdateManufacturerRequest ValidUpdate() => new()
    {
        ManufName = "TCL",
        ManufShortName = "TCL",
        ManufZip = "92618",
        ManufPhoneNum = "9495551234",
        ManufCountry = "US",
        GlManufCd = "63",
        RowVersion = Version
    };

    private static string[] Errors(Result<ManufacturerDto> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    [Fact]
    public async Task Required_fields_are_reported_with_the_legacy_captions()
    {
        var result = await _service.CreateAsync(new CreateManufacturerRequest { ManufName = " " });

        Assert.Equal(["Manufacturer Long Name is required."], Errors(result, "ManufName"));
        Assert.Equal(["Manufacturer Short Name is required."], Errors(result, "ManufShortName"));
        Assert.Equal(["ZIP Code is required."], Errors(result, "ManufZip"));
        Assert.Equal(["Phone Number is required."], Errors(result, "ManufPhoneNum"));
        Assert.Equal(["Country is required."], Errors(result, "ManufCountry"));
        Assert.Equal(["GL Manufacturer Code is required."], Errors(result, "GlManufCd"));
        Assert.Equal(6, result.Error.ValidationErrors!.Count);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Theory]
    [InlineData("ManufName", 36)]
    [InlineData("ManufShortName", 9)]
    [InlineData("ManufAddr1", 101)]
    [InlineData("ManufAddr2", 101)]
    [InlineData("ManufCity", 36)]
    [InlineData("ManufState", 4)]
    [InlineData("ManufZip", 10)]
    [InlineData("ManufPhoneNum", 21)]
    [InlineData("ManufCountry", 4)]
    public async Task Text_longer_than_the_legacy_text_box_is_rejected(string field, int length)
    {
        var request = Valid();
        typeof(CreateManufacturerRequest).GetProperty(field)!.SetValue(request, new string('A', length));

        var result = await _service.CreateAsync(request);

        Assert.Equal([$"Use at most {length - 1} characters."], Errors(result, field));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("A1")]
    [InlineData("-1")]
    public async Task The_gl_manufacturer_code_must_be_two_digits(string code)
    {
        var request = Valid();
        request.GlManufCd = code;

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Enter a two-digit GL manufacturer code."], Errors(result, "GlManufCd"));
    }

    [Fact]
    public async Task The_extension_is_numeric_like_the_legacy_text_box()
    {
        var request = Valid();
        request.ManufPhoneExt = "12A";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["Use digits only."], Errors(result, "ManufPhoneExt"));
    }

    [Fact]
    public async Task Create_upper_cases_and_trims_like_the_legacy_screen_and_defaults_active_and_code_off()
    {
        var result = await _service.CreateAsync(Valid());

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
        var saved = Assert.Single(_repository.Added);
        Assert.Equal("TCL TECHNOLOGY", saved.ManufName);
        Assert.Equal("TCL", saved.ManufShortName);
        Assert.Equal("1 MAIN ST", saved.ManufAddr1);
        Assert.Equal("IRVINE", saved.ManufCity);
        Assert.Equal("CA", saved.ManufState);
        Assert.Equal("US", saved.ManufCountry);
        Assert.Equal("9495551234", saved.ManufPhoneNum);
        Assert.Null(saved.ManufAddr2);
        Assert.Equal("Y", saved.ActiveInd);
        Assert.Equal("Y", saved.AllowCodeoffInd);
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task An_inactive_country_is_rejected()
    {
        var request = Valid();
        request.ManufCountry = "XX";

        var result = await _service.CreateAsync(request);

        Assert.Equal(["The country does not exist or is not active."], Errors(result, "ManufCountry"));
        Assert.Empty(_repository.Added);
    }

    [Fact]
    public async Task Update_keeps_the_code_off_flag_and_can_deactivate()
    {
        _repository.Existing = new Manufacturer { ManufId = 5, ManufName = "OLD", ManufCountry = "US", AllowCodeoffInd = "N", ActiveInd = "Y" };
        var request = ValidUpdate();
        request.ActiveInd = "n";

        var result = await _service.UpdateAsync([5], request);

        Assert.True(result.IsSuccess);
        Assert.Equal("N", _repository.Existing.ActiveInd);
        Assert.Equal("N", _repository.Existing.AllowCodeoffInd);
        Assert.Equal("TCL", _repository.Existing.ManufName);
    }

    [Fact]
    public async Task Update_needs_the_row_version()
    {
        var request = ValidUpdate();
        request.RowVersion = null;

        var result = await _service.UpdateAsync([5], request);

        Assert.True(result.IsFailure);
        Assert.Contains("RowVersion", result.Error.ValidationErrors!.Keys);
    }

    [Fact]
    public void The_catalog_routes_the_menu_to_the_screen_without_delete()
    {
        var table = SetupCatalog.FindByMenuName("Manufacturer");
        Assert.NotNull(table);
        Assert.Equal("manufacturers", table.Route);
        Assert.Equal(SetupDeleteMode.None, table.DeleteMode);
        Assert.Equal("Manufacturers", table.Title);
    }
}
