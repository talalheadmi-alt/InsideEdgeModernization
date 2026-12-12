using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Domain.Setup.Inventory;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Services;

/// <summary>
/// Warehouse bin locations. Legacy parity: no delete (users untick Active); a new bin must belong to an active parent
/// warehouse and to an existing (rack, upright, shelf) of dbo.bin, checked here so the user gets field errors, not a FK failure.
/// </summary>
public sealed class WhseBinService(
    IUnitOfWork unitOfWork,
    IReadRepository<WhseBin> reader,
    IValidator<CreateWhseBinRequest> createValidator,
    IValidator<UpdateWhseBinRequest> updateValidator,
    IWarehouseQueries queries)
    : GenericService<WhseBin, WhseBinDto, CreateWhseBinRequest, UpdateWhseBinRequest>(unitOfWork, reader, createValidator, updateValidator), IWhseBinService
{
    public override Task<Result<WhseBinDto>> CreateAsync(CreateWhseBinRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Rack = Upper(request.Rack);
        request.Shelf = Upper(request.Shelf);
        return base.CreateAsync(request, ct);
    }

    public Task<IReadOnlyList<ParentWarehouseOption>> GetWarehousesAsync(CancellationToken ct = default) =>
        queries.GetParentWarehousesAsync(ct);

    public Task<IReadOnlyList<string>> GetRacksAsync(CancellationToken ct = default) => queries.GetBinRacksAsync(ct);

    public Task<IReadOnlyList<byte>> GetUprightsAsync(CancellationToken ct = default) => queries.GetBinUprightsAsync(ct);

    public Task<IReadOnlyList<string>> GetShelvesAsync(CancellationToken ct = default) => queries.GetBinShelvesAsync(ct);

    public Task<IReadOnlyList<BinLocationOption>> GetBinLocationsAsync(string? rack, byte? upright, CancellationToken ct = default) =>
        queries.GetBinLocationsAsync(Upper(rack), upright, ct);

    protected override async Task<Error?> ValidateCreateAsync(CreateWhseBinRequest request, CancellationToken ct)
    {
        var errors = new FieldErrors();

        if (request.WhseId is { } whseId && await queries.FindWarehouseAsync(whseId, ct) is not { IsActiveParent: true })
        {
            errors.Add(nameof(CreateWhseBinRequest.WhseId), ErrorMessages.WhseBinWarehouseInvalid);
        }

        if (request is { Rack: { } rack, Upright: { } upright, Shelf: { } shelf } && !await queries.BinExistsAsync(rack, upright, shelf, ct))
        {
            errors.Add(nameof(CreateWhseBinRequest.Rack), ErrorMessages.WhseBinBinNotFound);
        }

        return errors.ToError();
    }

    private static string? Upper(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
