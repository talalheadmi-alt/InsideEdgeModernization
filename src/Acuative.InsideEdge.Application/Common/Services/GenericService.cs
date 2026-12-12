using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.Metadata;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Common.Services;

/// <summary>
/// The CRUD use cases of a setup table. Create and update requests are checked by their FluentValidation validators
/// (generated from the request attributes) before anything is read or written.
/// </summary>
public abstract class GenericService<TEntity, TDto, TCreate, TUpdate>(
    IUnitOfWork unitOfWork,
    IReadRepository<TEntity> reader,
    IValidator<TCreate> createValidator,
    IValidator<TUpdate> updateValidator)
    : IGenericService<TEntity, TDto, TCreate, TUpdate>
    where TEntity : class
    where TDto : class
    where TCreate : class
    where TUpdate : class
{
    protected IUnitOfWork UnitOfWork { get; } = unitOfWork;

    protected IReadRepository<TEntity> Reader { get; } = reader;

    protected IGenericRepository<TEntity> Repository => UnitOfWork.Repository<TEntity>();

    /// <summary>
    /// The store of the BusinessData.xml lists, for tables with legacy combo columns (<see cref="Setup.Lookups.SetupLookups.ListFields"/>).
    /// Null (no list check) unless the entity service overrides it.
    /// </summary>
    protected virtual IBusinessDataStore? BusinessData => null;

    /// <summary>The setup route of <typeparamref name="TEntity"/> (null for other tables): its legacy grid rules apply.</summary>
    private static readonly string? LegacyRoute = LegacyGridRules.RouteOf(typeof(TEntity));

    public virtual async Task<Result<PagedResult<TDto>>> GetPageAsync(PageRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (ObjectValidator.Validate(request) is { } invalid)
        {
            return invalid;
        }

        return await Reader.GetPageAsync<TDto>(request.Normalize(), ct);
    }

    public virtual async Task<Result<TDto>> GetAsync(object[] key, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        var dto = await Reader.GetByKeyAsync<TDto>(key, ct);
        return dto is null ? GenericErrors.NotFound : dto;
    }

    public virtual async Task<Result<TDto>> CreateAsync(TCreate request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if ((await createValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        if (await CheckLegacyRulesAsync(request, ct) is { } legacyInvalid)
        {
            return legacyInvalid;
        }

        if (await ValidateCreateAsync(request, ct) is { } rejected)
        {
            return rejected;
        }

        var repository = Repository;
        if (!repository.IsKeyGenerated)
        {
            var key = repository.GetKey(request);
            if (key.Any(IsMissing))
            {
                return GenericErrors.KeyRequired;
            }

            if (await repository.ExistsAsync(Required(key), ct))
            {
                return GenericErrors.Duplicate;
            }
        }

        var entity = repository.CreateFrom(request);
        if (LegacyRoute is not null)
        {
            LegacyGridRules.Normalize(LegacyRoute, entity, before: null);
        }

        if (await OnCreatingAsync(entity, request, ct) is { } stopped)
        {
            return stopped;
        }

        await repository.AddAsync(entity, ct);

        var saved = await SaveAsync(ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        return await ReadBackAsync(Required(repository.GetKey(entity)), ct);
    }

    public virtual async Task<Result<TDto>> UpdateAsync(object[] key, TUpdate request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(request);

        if ((await updateValidator.ValidateAsync(request, ct)).ToError() is { } invalid)
        {
            return invalid;
        }

        if (await CheckLegacyRulesAsync(request, ct) is { } legacyInvalid)
        {
            return legacyInvalid;
        }

        if (typeof(IRowVersioned).IsAssignableFrom(typeof(TEntity)) && RowVersionOf(request) is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        var repository = Repository;
        var entity = await repository.FindAsync(key, ct);
        if (entity is null)
        {
            return GenericErrors.NotFound;
        }

        if (await ValidateUpdateAsync(entity, request, ct) is { } rejected)
        {
            return rejected;
        }

        var before = LegacyRoute is null ? null : LegacyGridRules.Snapshot(entity);
        repository.UpdateFrom(entity, request);
        if (LegacyRoute is not null)
        {
            LegacyGridRules.Normalize(LegacyRoute, entity, before);
        }

        if (await OnUpdatingAsync(entity, request, ct) is { } stopped)
        {
            return stopped;
        }

        var saved = await SaveAsync(ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        return await ReadBackAsync(key, ct);
    }

    public virtual async Task<Result> DeleteAsync(object[] key, byte[]? rowVersion, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(key);

        var repository = Repository;
        var entity = await repository.FindAsync(key, ct);
        if (entity is null)
        {
            return GenericErrors.NotFound;
        }

        if (entity is IRowVersioned)
        {
            if (rowVersion is not { Length: > 0 })
            {
                return GenericErrors.RowVersionRequired;
            }

            repository.SetExpectedRowVersion(entity, rowVersion);
        }

        if (await OnDeletingAsync(entity, ct) is { } stopped)
        {
            return stopped;
        }

        if (entity is IHasActiveFlag active)
        {
            active.ActiveInd = ActiveFlag.No;
        }
        else
        {
            repository.Remove(entity);
        }

        return await SaveAsync(ct);
    }

    protected virtual Task<Error?> ValidateCreateAsync(TCreate request, CancellationToken ct) => Task.FromResult<Error?>(null);

    protected virtual Task<Error?> ValidateUpdateAsync(TEntity existing, TUpdate request, CancellationToken ct) => Task.FromResult<Error?>(null);

    protected virtual Task<Error?> OnCreatingAsync(TEntity entity, TCreate request, CancellationToken ct) => Task.FromResult<Error?>(null);

    protected virtual Task<Error?> OnUpdatingAsync(TEntity entity, TUpdate request, CancellationToken ct) => Task.FromResult<Error?>(null);

    protected virtual Task<Error?> OnDeletingAsync(TEntity entity, CancellationToken ct) => Task.FromResult<Error?>(null);

    private async Task<Error?> CheckLegacyRulesAsync(object request, CancellationToken ct)
    {
        if (LegacyRoute is null)
        {
            return null;
        }

        return LegacyGridRules.CheckColumns(LegacyRoute, request)
            ?? (BusinessData is { } store ? await LegacyGridRules.CheckListsAsync(store, LegacyRoute, request, ct) : null);
    }

    protected async Task<Result<TDto>> ReadBackAsync(object[] keyValues, CancellationToken ct)
    {
        var dto = await Reader.GetByKeyAsync<TDto>(keyValues, ct);
        return dto is null ? GenericErrors.NotFound : dto;
    }

    protected async Task<Result> SaveAsync(CancellationToken ct)
    {
        try
        {
            await UnitOfWork.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (DuplicateKeyException)
        {
            return GenericErrors.Duplicate;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }
    }

    private static bool IsMissing(object? value) =>
        value is null || (value is string text && string.IsNullOrWhiteSpace(text));

    private static object[] Required(object?[] keyValues) =>
        Array.ConvertAll(keyValues, value => value ?? throw new InvalidOperationException("A key value is missing."));

    private static byte[]? RowVersionOf(TUpdate request) =>
        typeof(TUpdate).GetProperty(nameof(IRowVersioned.RowVersion))?.GetValue(request) as byte[];
}
