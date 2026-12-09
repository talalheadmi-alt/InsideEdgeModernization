using System.Data;
using System.Linq.Expressions;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

internal sealed class FakeCurrentUser(int? employeeId, AuthenticationMode mode = AuthenticationMode.InsidEdge) : ICurrentUser
{
    public int? EmployeeId => employeeId;
    public AuthenticationMode? AuthenticationMode => mode;
    public string? IpAddress => "10.0.0.1";
}

/// <summary>In-memory repository: enough for code that lists, adds and saves entities.</summary>
internal sealed class InMemoryRepository<TEntity> : IGenericRepository<TEntity> where TEntity : class
{
    public List<TEntity> Items { get; } = [];

    public bool IsKeyGenerated => true;

    public ValueTask<TEntity?> FindAsync(object[] keyValues, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<bool> ExistsAsync(object[] keyValues, CancellationToken ct = default) => throw new NotSupportedException();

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

    public object?[] GetKey(object source) => throw new NotSupportedException();

    public TEntity CreateFrom(object source) => throw new NotSupportedException();

    public void UpdateFrom(TEntity entity, object source) => throw new NotSupportedException();

    public void SetExpectedRowVersion(TEntity entity, byte[] rowVersion)
    {
    }
}

/// <summary>Read repository for code paths that must not read: every member throws.</summary>
internal sealed class UnusedReadRepository<TEntity> : IReadRepository<TEntity> where TEntity : class
{
    public Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default) where TDto : class =>
        throw new NotSupportedException();

    public Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class =>
        throw new NotSupportedException();
}

/// <summary>Unit of work over in-memory repositories. SaveChanges can be made to throw.</summary>
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = new();

    public int Saves { get; private set; }

    public Exception? SaveException { get; set; }

    public InMemoryRepository<TEntity> Set<TEntity>() where TEntity : class
    {
        if (!_repositories.TryGetValue(typeof(TEntity), out var repository))
        {
            repository = new InMemoryRepository<TEntity>();
            _repositories[typeof(TEntity)] = repository;
        }

        return (InMemoryRepository<TEntity>)repository;
    }

    public IGenericRepository<TEntity> Repository<TEntity>() where TEntity : class => Set<TEntity>();

    public IDapperContext Dapper => throw new NotSupportedException();

    public bool HasActiveTransaction => false;

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        if (SaveException is not null)
        {
            throw SaveException;
        }

        Saves++;
        return Task.FromResult(0);
    }

    public Task BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default) => Task.CompletedTask;

    public Task CommitTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task RollbackTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default) =>
        operation(ct);

    public Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default) =>
        operation(ct);
}
