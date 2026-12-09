using System.Data;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.Infrastructure.Persistence;

public sealed class UnitOfWork(AppDbContext context, IDapperContext dapper, IServiceProvider services) : IUnitOfWork, IAsyncDisposable
{
    private readonly Dictionary<Type, object> _repositories = [];
    private IDbContextTransaction? _transaction;

    public IDapperContext Dapper => dapper;

    public bool HasActiveTransaction => context.Database.CurrentTransaction is not null;

    public IGenericRepository<TEntity> Repository<TEntity>() where TEntity : class
    {
        if (!_repositories.TryGetValue(typeof(TEntity), out var repository))
        {
            repository = services.GetRequiredService<IGenericRepository<TEntity>>();
            _repositories[typeof(TEntity)] = repository;
        }

        return (IGenericRepository<TEntity>)repository;
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException("The row was changed or deleted since it was read.", ex);
        }
        catch (DbUpdateException ex) when (SqlServerErrors.IsDuplicateKey(ex))
        {
            throw new DuplicateKeyException("A row with the same key already exists.", ex);
        }
        catch (DbUpdateException ex) when (SqlServerErrors.IsConstraintViolation(ex))
        {
            throw new ReferenceConstraintException("A foreign key or check constraint rejected the change.", ex);
        }
    }

    public async Task BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default)
    {
        if (HasActiveTransaction)
        {
            throw new InvalidOperationException("A transaction is already active. Commit or roll it back first.");
        }

        _transaction = await context.Database.BeginTransactionAsync(isolationLevel, ct);
    }

    public async Task CommitTransactionAsync(CancellationToken ct = default)
    {
        var transaction = _transaction ?? throw new InvalidOperationException("There is no active transaction to commit.");

        try
        {
            await SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        finally
        {
            await transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken ct = default)
    {
        var transaction = _transaction ?? throw new InvalidOperationException("There is no active transaction to roll back.");

        try
        {
            await transaction.RollbackAsync(ct);
        }
        finally
        {
            await transaction.DisposeAsync();
            _transaction = null;
            context.ChangeTracker.Clear();
        }
    }

    public Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        return ExecuteInTransactionAsync<bool>(
            async token =>
            {
                await operation(token);
                return true;
            },
            isolationLevel,
            ct);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        if (HasActiveTransaction)
        {
            var joined = await operation(ct);
            await SaveChangesAsync(ct);
            return joined;
        }

        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async token =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync(isolationLevel, token);
            var result = await operation(token);
            await SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            return result;
        }, ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }
}
