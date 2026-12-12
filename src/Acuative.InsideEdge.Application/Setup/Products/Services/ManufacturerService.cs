using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Setup.Products;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Services;

/// <summary>
/// Manufacturers (legacy Product\Manufacturers.cs and usp_i_u_manufacturer). No delete: a manufacturer is deactivated with
/// ActiveInd. Requests are normalised like the legacy screen (upper-case text boxes, trimmed values, empty text as null,
/// Active checked by default on a new record), then the field validators run, then the country check.
/// allow_codeoff_ind is not on the screen: new rows get 'Y' (the column default) and updates leave it unchanged.
/// </summary>
public sealed class ManufacturerService(
    IUnitOfWork unitOfWork,
    IReadRepository<Manufacturer> reader,
    IValidator<CreateManufacturerRequest> createValidator,
    IValidator<UpdateManufacturerRequest> updateValidator,
    IWarehouseQueries addressQueries)
    : GenericService<Manufacturer, ManufacturerDto, CreateManufacturerRequest, UpdateManufacturerRequest>(unitOfWork, reader, createValidator, updateValidator), IManufacturerService
{
    public override Task<Result<ManufacturerDto>> CreateAsync(CreateManufacturerRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Normalize(request, isCreate: true);
        return base.CreateAsync(request, ct);
    }

    public override Task<Result<ManufacturerDto>> UpdateAsync(object[] key, UpdateManufacturerRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Normalize(request, isCreate: false);
        return base.UpdateAsync(key, request, ct);
    }

    public Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default) =>
        addressQueries.GetCountriesAsync(ct);

    public Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default) =>
        addressQueries.GetStatesAsync(Upper(country), ct);

    protected override Task<Error?> ValidateCreateAsync(CreateManufacturerRequest request, CancellationToken ct) =>
        CheckCountryAsync(request.ManufCountry!, ct);

    protected override Task<Error?> ValidateUpdateAsync(Manufacturer existing, UpdateManufacturerRequest request, CancellationToken ct) =>
        CheckCountryAsync(request.ManufCountry!, ct);

    /// <summary>Legacy save normalisation. On create a missing ActiveInd is 'Y' (the check box is checked on a new record).</summary>
    internal static void Normalize(IManufacturerRequest request, bool isCreate)
    {
        request.ManufName = Upper(request.ManufName);
        request.ManufShortName = Upper(request.ManufShortName);
        request.ManufAddr1 = Upper(request.ManufAddr1);
        request.ManufAddr2 = Upper(request.ManufAddr2);
        request.ManufCity = Upper(request.ManufCity);
        request.ManufState = Upper(request.ManufState);
        request.ManufCountry = Upper(request.ManufCountry);
        request.ManufZip = Upper(request.ManufZip);
        request.ManufPhoneNum = Clean(request.ManufPhoneNum);
        request.ManufPhoneExt = Clean(request.ManufPhoneExt);
        request.GlManufCd = Clean(request.GlManufCd);
        request.ActiveInd = Upper(request.ActiveInd) ?? (isCreate ? ActiveFlag.Yes : null);
    }

    private async Task<Error?> CheckCountryAsync(string country, CancellationToken ct)
    {
        var errors = new FieldErrors();
        if (!await addressQueries.IsActiveCountryAsync(country, ct))
        {
            errors.Add(nameof(IManufacturerRequest.ManufCountry), ErrorMessages.CountryNotActive);
        }

        return errors.ToError();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Upper(string? value) => Clean(value)?.ToUpperInvariant();
}
