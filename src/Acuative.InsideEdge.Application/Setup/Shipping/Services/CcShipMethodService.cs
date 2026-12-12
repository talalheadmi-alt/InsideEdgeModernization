using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Persistence;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Services;

/// <summary>
/// Client shipping markups (legacy menu "Client Shipping Methods", GenericMaintanceForm table cc_ship_method).
/// Legacy behaviour: client, shipping code and markup are required, the contract is optional; the three key columns are
/// read-only once saved, so an update changes only the markup; two rows with the same client, contract and shipping
/// code are a duplicate; there is no delete. Rows are read and written with ISNULL(contract_cd, '') through
/// <see cref="ICcShipMethodQueries"/> because the table has no primary key (see <see cref="CcShipMethod"/>);
/// last_update_userid and last_update_dt are set here the same way the EF audit interceptor sets them.
/// </summary>
public sealed class CcShipMethodService(
    IUnitOfWork unitOfWork,
    IReadRepository<CcShipMethod> reader,
    IValidator<CreateCcShipMethodRequest> createValidator,
    IValidator<UpdateCcShipMethodRequest> updateValidator,
    ICcShipMethodQueries queries,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : GenericService<CcShipMethod, CcShipMethodDto, CreateCcShipMethodRequest, UpdateCcShipMethodRequest>(unitOfWork, reader, createValidator, updateValidator),
      ICcShipMethodService
{
    private readonly IValidator<CreateCcShipMethodRequest> _createValidator = createValidator;
    private readonly IValidator<UpdateCcShipMethodRequest> _updateValidator = updateValidator;

    public override Task<Result<CcShipMethodDto>> GetAsync(object[] key, CancellationToken ct = default) =>
        base.GetAsync(ToKeyValues(ToKey(key)), ct);

    public override async Task<Result<CcShipMethodDto>> CreateAsync(CreateCcShipMethodRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.ContractCd = Clean(request.ContractCd);
        request.ShipCd = Clean(request.ShipCd)?.ToUpperInvariant();

        if ((await _createValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        var key = new CcShipMethodKey(request.ClientId!.Value, request.ContractCd ?? string.Empty, request.ShipCd!);
        var errors = new FieldErrors();
        var clientExists = await queries.ClientExistsAsync(key.ClientId, ct);
        if (!clientExists)
        {
            errors.Add(nameof(CreateCcShipMethodRequest.ClientId), ErrorMessages.ClientNotFound);
        }
        else if (key.ContractCd.Length > 0 && !await queries.ContractExistsAsync(key.ClientId, key.ContractCd, ct))
        {
            errors.Add(nameof(CreateCcShipMethodRequest.ContractCd), ErrorMessages.ShipMarkupContractInvalid);
        }

        if (!await queries.ShipMethodExistsAsync(key.ShipCd, ct))
        {
            errors.Add(nameof(CreateCcShipMethodRequest.ShipCd), ErrorMessages.ShipMethodNotFound);
        }

        if (errors.ToError() is { } rejected)
        {
            return rejected;
        }

        if (await queries.ExistsAsync(key, ct))
        {
            return GenericErrors.Duplicate;
        }

        await queries.InsertAsync(key, request.MarkupPct!.Value, currentUser.EmployeeId ?? 0, Now(), ct);
        return await ReadBackAsync(ToKeyValues(key), ct);
    }

    public override async Task<Result<CcShipMethodDto>> UpdateAsync(object[] key, UpdateCcShipMethodRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(request);

        if ((await _updateValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        if (request.RowVersion is not { Length: > 0 } rowVersion)
        {
            return GenericErrors.RowVersionRequired;
        }

        var rowKey = ToKey(key);
        if (!await queries.ExistsAsync(rowKey, ct))
        {
            return GenericErrors.NotFound;
        }

        var written = await queries.UpdateMarkupAsync(rowKey, request.MarkupPct!.Value, rowVersion, currentUser.EmployeeId ?? 0, Now(), ct);
        if (written == 0)
        {
            return await queries.ExistsAsync(rowKey, ct) ? GenericErrors.ConcurrencyConflict : GenericErrors.NotFound;
        }

        return await ReadBackAsync(ToKeyValues(rowKey), ct);
    }

    /// <summary>The legacy generic form had no Delete button for cc_ship_method; no endpoint calls this.</summary>
    public override Task<Result> DeleteAsync(object[] key, byte[]? rowVersion, CancellationToken ct = default) =>
        throw new NotSupportedException("Client shipping markups cannot be deleted.");

    public Task<IReadOnlyList<ShipMarkupClientOption>> GetClientsAsync(CancellationToken ct = default) => queries.GetClientsAsync(ct);

    public Task<IReadOnlyList<ShipMarkupContractOption>> GetContractsAsync(int? clientId, CancellationToken ct = default) =>
        queries.GetContractsAsync(clientId, ct);

    public Task<IReadOnlyList<ShipMarkupMethodOption>> GetShipMethodsAsync(CancellationToken ct = default) => queries.GetShipMethodsAsync(ct);

    /// <summary>[clientId, contractCd (null or "" for none), shipCd] as the route gives them.</summary>
    internal static CcShipMethodKey ToKey(object[] key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length != 3)
        {
            throw new ArgumentException("Expected client id, contract code and shipping code.", nameof(key));
        }

        return new CcShipMethodKey(
            Convert.ToInt32(key[0], System.Globalization.CultureInfo.InvariantCulture),
            Clean(key[1] as string) ?? string.Empty,
            (Clean(key[2] as string) ?? string.Empty).ToUpperInvariant());
    }

    private static object[] ToKeyValues(CcShipMethodKey key) => [key.ClientId, key.ContractCd, key.ShipCd];

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
