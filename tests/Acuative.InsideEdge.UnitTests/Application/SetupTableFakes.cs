using System.Data;
using System.Linq.Expressions;
using System.Reflection;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// A unit of work whose repositories keep rows in memory and copy request values by property name, like the EF
/// GenericRepository: keys are the properties named in <see cref="Keys"/>, a null request value never clears a non-nullable
/// property, and text is trimmed. Enough to run the generic setup services end to end without a database.
/// </summary>
internal sealed class SetupTableUnitOfWork : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = [];

    /// <summary>Key property names per entity type.</summary>
    public Dictionary<Type, string[]> Keys { get; } = [];

    public int Saves { get; private set; }

    public SetupTableRepository<TEntity> Set<TEntity>() where TEntity : class
    {
        if (!_repositories.TryGetValue(typeof(TEntity), out var repository))
        {
            repository = new SetupTableRepository<TEntity>(Keys.TryGetValue(typeof(TEntity), out var keys) ? keys : []);
            _repositories[typeof(TEntity)] = repository;
        }

        return (SetupTableRepository<TEntity>)repository;
    }

    public IGenericRepository<TEntity> Repository<TEntity>() where TEntity : class => Set<TEntity>();

    public IDapperContext Dapper => throw new NotSupportedException();

    public bool HasActiveTransaction => false;

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        Saves++;
        return Task.FromResult(1);
    }

    public Task BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default) => Task.CompletedTask;

    public Task CommitTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task RollbackTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default) =>
        operation(ct);

    public Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default) =>
        operation(ct);

}

internal sealed class SetupTableRepository<TEntity>(string[] keys) : IGenericRepository<TEntity> where TEntity : class
{
    private static readonly PropertyInfo[] Properties = typeof(TEntity).GetProperties(BindingFlags.Public | BindingFlags.Instance);

    public List<TEntity> Items { get; } = [];

    public bool IsKeyGenerated => false;

    public ValueTask<TEntity?> FindAsync(object[] keyValues, CancellationToken ct = default) =>
        ValueTask.FromResult(Items.FirstOrDefault(item => GetKey(item).SequenceEqual(keyValues.Select(v => (object?)v))));

    public async Task<bool> ExistsAsync(object[] keyValues, CancellationToken ct = default) => await FindAsync(keyValues, ct) is not null;

    public Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default) =>
        Task.FromResult(Items.AsQueryable().FirstOrDefault(predicate));

    public Task<IReadOnlyList<TEntity>> ListAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TEntity>>(predicate is null ? Items.ToList() : Items.AsQueryable().Where(predicate).ToList());

    public Task AddAsync(TEntity entity, CancellationToken ct = default)
    {
        Items.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(TEntity entity)
    {
    }

    public void Remove(TEntity entity) => Items.Remove(entity);

    public object?[] GetKey(object source) =>
        keys.Select(name => Normalize(source.GetType().GetProperty(name)?.GetValue(source))).ToArray();

    public TEntity CreateFrom(object source)
    {
        var entity = Activator.CreateInstance<TEntity>();
        Copy(entity, source, includeKey: true);
        return entity;
    }

    public void UpdateFrom(TEntity entity, object source) => Copy(entity, source, includeKey: false);

    public void SetExpectedRowVersion(TEntity entity, byte[] rowVersion)
    {
    }

    private void Copy(TEntity entity, object source, bool includeKey)
    {
        foreach (var target in Properties.Where(p => p.CanWrite))
        {
            if ((!includeKey && keys.Contains(target.Name)) || target.Name is "LastUpdateUserId" or "LastUpdateDt" or "RowVersion")
            {
                continue;
            }

            if (source.GetType().GetProperty(target.Name) is not { CanRead: true } from)
            {
                continue;
            }

            var value = Normalize(from.GetValue(source));
            var nullable = !target.PropertyType.IsValueType || Nullable.GetUnderlyingType(target.PropertyType) is not null;
            if (value is null && !nullable)
            {
                continue;
            }

            target.SetValue(entity, value);
        }
    }

    private static object? Normalize(object? value) => value switch
    {
        string text when string.IsNullOrWhiteSpace(text) => null,
        string text => text.Trim(),
        _ => value
    };
}

/// <summary>Reads back nothing: the services' read-back after a save returns NotFound, which the tests do not inspect.</summary>
internal sealed class EmptyReadRepository<TEntity> : IReadRepository<TEntity> where TEntity : class
{
    public Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default) where TDto : class =>
        throw new NotSupportedException();

    public Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class =>
        Task.FromResult<TDto?>(null);
}
