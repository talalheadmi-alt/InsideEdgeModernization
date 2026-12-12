using System.Data;
using System.Linq.Expressions;
using System.Reflection;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>In-memory answers of the warehouse rule queries, with the arguments of the last calls.</summary>
internal sealed class FakeWarehouseQueries : IWarehouseQueries
{
    public HashSet<string> ActiveCountries { get; } = new(StringComparer.OrdinalIgnoreCase) { "USA" };

    public Dictionary<int, EmployeeFacts> Employees { get; } = new();

    /// <summary>emp_id -> whse_id of its non-depot warehouse.</summary>
    public Dictionary<int, int> NonDepotAssignments { get; } = new();

    /// <summary>whse_id of existing test rooms, per parent.</summary>
    public Dictionary<int, List<int>> TestRooms { get; } = new();

    public Dictionary<int, WarehouseFacts> Warehouses { get; } = new();

    public List<ParentWarehouseOption> ParentWarehouses { get; } = [];

    public HashSet<(string Rack, byte Upright, string Shelf)> Bins { get; } = [];

    public List<(string Rack, byte Upright, string Shelf)> BinChecks { get; } = [];

    public Task<bool> IsActiveCountryAsync(string country, CancellationToken ct = default) => Task.FromResult(ActiveCountries.Contains(country));

    public Task<EmployeeFacts?> FindEmployeeAsync(int empId, CancellationToken ct = default) =>
        Task.FromResult(Employees.GetValueOrDefault(empId));

    public Task<int?> FindOtherNonDepotWarehouseAsync(int empId, int? excludeWhseId, CancellationToken ct = default) =>
        Task.FromResult(NonDepotAssignments.TryGetValue(empId, out var whseId) && whseId != excludeWhseId ? whseId : (int?)null);

    public Task<int> CountTestRoomsAsync(int parentWhseId, int? excludeWhseId, CancellationToken ct = default) =>
        Task.FromResult(TestRooms.GetValueOrDefault(parentWhseId)?.Count(id => id != excludeWhseId) ?? 0);

    public Task<WarehouseFacts?> FindWarehouseAsync(int whseId, CancellationToken ct = default) =>
        Task.FromResult(Warehouses.GetValueOrDefault(whseId));

    public Task<bool> BinExistsAsync(string rack, byte upright, string shelf, CancellationToken ct = default)
    {
        BinChecks.Add((rack, upright, shelf));
        return Task.FromResult(Bins.Contains((rack, upright, shelf)));
    }

    public Task<IReadOnlyList<SubWarehouseDto>> GetSubWarehousesAsync(int parentWhseId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SubWarehouseDto>>([new SubWarehouseDto(99, "TEST ROOM", "Y", "5551234")]);

    public Task<IReadOnlyList<ParentWarehouseOption>> GetParentWarehousesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ParentWarehouseOption>>(ParentWarehouses);

    public Task<IReadOnlyList<WarehouseEmployeeOption>> GetEmployeesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<string>> GetBinRacksAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<byte>> GetBinUprightsAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<string>> GetBinShelvesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<BinLocationOption>> GetBinLocationsAsync(string? rack, byte? upright, CancellationToken ct = default) =>
        throw new NotSupportedException();
}

/// <summary>Repository over at most one stored entity; create and update copy the request properties by name.</summary>
internal sealed class StubRepository<TEntity> : IGenericRepository<TEntity> where TEntity : class, new()
{
    public TEntity? Existing { get; set; }

    public List<TEntity> Added { get; } = [];

    public bool KeyGenerated { get; set; } = true;

    public bool IsKeyGenerated => KeyGenerated;

    public ValueTask<TEntity?> FindAsync(object[] keyValues, CancellationToken ct = default) => ValueTask.FromResult(Existing);

    public Task<bool> ExistsAsync(object[] keyValues, CancellationToken ct = default) => Task.FromResult(false);

    public Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<TEntity>> ListAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken ct = default) => throw new NotSupportedException();

    public Task AddAsync(TEntity entity, CancellationToken ct = default)
    {
        Added.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(TEntity entity)
    {
    }

    public void Remove(TEntity entity) => throw new NotSupportedException();

    public object?[] GetKey(object source) => [1];

    public TEntity CreateFrom(object source)
    {
        var entity = new TEntity();
        Copy(source, entity);
        return entity;
    }

    public void UpdateFrom(TEntity entity, object source) => Copy(source, entity);

    public void SetExpectedRowVersion(TEntity entity, byte[] rowVersion)
    {
    }

    private static void Copy(object source, TEntity target)
    {
        foreach (var property in source.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var targetProperty = typeof(TEntity).GetProperty(property.Name);
            var value = property.GetValue(source);
            if (targetProperty is { CanWrite: true } && (value is not null || Nullable.GetUnderlyingType(targetProperty.PropertyType) is not null))
            {
                targetProperty.SetValue(target, value);
            }
        }
    }
}

internal sealed class StubUnitOfWork<TEntity>(StubRepository<TEntity> repository) : IUnitOfWork where TEntity : class, new()
{
    public int Saves { get; private set; }

    /// <summary>Thrown by SaveChanges when set (for example a concurrency conflict).</summary>
    public Exception? SaveException { get; set; }

    public IGenericRepository<T> Repository<T>() where T : class =>
        repository as IGenericRepository<T> ?? throw new NotSupportedException();

    public IDapperContext Dapper => throw new NotSupportedException();

    public bool HasActiveTransaction => false;

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        if (SaveException is not null)
        {
            throw SaveException;
        }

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

/// <summary>Read repository whose read-back returns an empty DTO.</summary>
internal sealed class StubReadRepository<TEntity> : IReadRepository<TEntity> where TEntity : class
{
    public Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default) where TDto : class =>
        throw new NotSupportedException();

    public Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class =>
        Task.FromResult((TDto?)Activator.CreateInstance(typeof(TDto)));
}
