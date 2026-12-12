using System.Data;
using System.Linq.Expressions;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Persistence;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>In-memory answers of the Client Inventory / Receiving report queries.</summary>
internal sealed class FakeAutomatedReportQueries : IAutomatedReportQueries
{
    public HashSet<int> Clients { get; } = [19];

    public Dictionary<int, List<string>> Contracts { get; } = new() { [19] = ["ATTS001", "ATTS002", "ATTS003"] };

    public Dictionary<int, List<int>> Subclients { get; } = new() { [19] = [1, 2] };

    public List<SerialAttributeOption> Attributes { get; } =
        [new("1-3", "SECURITY LICENCES - Data PAK ID"), new("1-4", "SECURITY LICENCES - SEC PAK ID"), new("3-1", "CELLULAR - IMEI Number"), new("3-2", "CELLULAR - MDN")];

    public Dictionary<string, List<AppLookupOption>> Lookups { get; } = new()
    {
        [AutomatedReportLists.InventoryReportTypeGroup] = [new(0, "Summary & Details"), new(1, "Summary"), new(2, "Details")],
        [AutomatedReportLists.InventoryShortageGroup] = [new(0, "No"), new(1, "Immediate"), new(2, "Forecasted"), new(3, "All")],
        [AutomatedReportLists.ReceivingReportTypeGroup] = [new(0, "Summary & Details"), new(1, "Summary"), new(2, "Details")],
    };

    public Task<IReadOnlyList<ReportClientOption>> GetClientsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ReportClientOption>>(Clients.Select(c => new ReportClientOption(c, $"CLIENT {c}", "Y")).ToList());

    public Task<bool> ClientExistsAsync(int clientId, CancellationToken ct = default) => Task.FromResult(Clients.Contains(clientId));

    public Task<IReadOnlyList<ReportContractOption>> GetActiveContractsAsync(int clientId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ReportContractOption>>(
            Contracts.GetValueOrDefault(clientId, []).Select(c => new ReportContractOption(clientId, c, c, DateTime.Today.AddYears(1))).ToList());

    public Task<IReadOnlyList<string>> GetContractCodesAsync(int clientId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(Contracts.GetValueOrDefault(clientId, []));

    public Task<IReadOnlyList<ReportSubclientOption>> GetActiveSubclientsAsync(int clientId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ReportSubclientOption>>(Subclients.GetValueOrDefault(clientId, []).Select(s => new ReportSubclientOption(s, $"SUB {s}")).ToList());

    public Task<IReadOnlyList<int>> GetSubclientIdsAsync(int clientId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<int>>(Subclients.GetValueOrDefault(clientId, []));

    public Task<IReadOnlyList<SerialAttributeOption>> GetSerialAttributesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SerialAttributeOption>>(Attributes);

    public Task<IReadOnlyList<AppLookupOption>> GetAppLookupAsync(string groupName, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AppLookupOption>>(Lookups.GetValueOrDefault(groupName, []));
}

/// <summary>Operation level per (menu, operation); every other answer is None.</summary>
internal sealed class FakeOperationPermissions : IPermissionService
{
    public Dictionary<(string Menu, string Operation), PermissionLevel> Operations { get; } = new();

    public List<int> EmployeesAsked { get; } = [];

    public Task<UserPermissions> GetAsync(int employeeId, CancellationToken ct = default) => Task.FromResult(UserPermissions.Empty);

    public Task<PermissionLevel> GetFormLevelAsync(int employeeId, string menuName, CancellationToken ct = default) =>
        Task.FromResult(PermissionLevel.Update);

    public Task<PermissionLevel> GetOperationLevelAsync(int employeeId, string menuName, string operationName, CancellationToken ct = default)
    {
        EmployeesAsked.Add(employeeId);
        return Task.FromResult(Operations.GetValueOrDefault((menuName, operationName), PermissionLevel.None));
    }
}

/// <summary>A clock frozen at one local time.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>An in-memory table: ListAsync filters, AddAsync and Remove change the list.</summary>
internal sealed class ListRepository<TEntity> : IGenericRepository<TEntity> where TEntity : class
{
    public List<TEntity> Rows { get; } = [];

    public List<TEntity> Removed { get; } = [];

    public bool IsKeyGenerated => false;

    public ValueTask<TEntity?> FindAsync(object[] keyValues, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<bool> ExistsAsync(object[] keyValues, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default) =>
        Task.FromResult(Rows.AsQueryable().FirstOrDefault(predicate));

    public Task<IReadOnlyList<TEntity>> ListAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TEntity>>(predicate is null ? Rows.ToList() : Rows.AsQueryable().Where(predicate).ToList());

    public Task AddAsync(TEntity entity, CancellationToken ct = default)
    {
        Rows.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(TEntity entity)
    {
    }

    public void Remove(TEntity entity)
    {
        Rows.Remove(entity);
        Removed.Add(entity);
    }

    public object?[] GetKey(object source) => throw new NotSupportedException();

    public TEntity CreateFrom(object source) => throw new NotSupportedException();

    public void UpdateFrom(TEntity entity, object source) => throw new NotSupportedException();

    public void SetExpectedRowVersion(TEntity entity, byte[] rowVersion)
    {
    }
}

/// <summary>A unit of work over several in-memory repositories (one per entity type).</summary>
internal sealed class MultiUnitOfWork(params object[] repositories) : IUnitOfWork
{
    public int Saves { get; private set; }

    public int Transactions { get; private set; }

    public Exception? SaveException { get; set; }

    public IGenericRepository<T> Repository<T>() where T : class =>
        repositories.OfType<IGenericRepository<T>>().FirstOrDefault() ?? throw new NotSupportedException(typeof(T).Name);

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

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default)
    {
        Transactions++;
        await operation(ct);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default)
    {
        Transactions++;
        return await operation(ct);
    }
}
