using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

public class GenericRepository<TEntity>(AppDbContext context) : IGenericRepository<TEntity> where TEntity : class
{
    private static readonly ConcurrentDictionary<(Type Type, string Name), PropertyInfo?> SourceProperties = new();

    protected AppDbContext Context { get; } = context;

    protected DbSet<TEntity> Set => Context.Set<TEntity>();

    protected IEntityType EntityType => Context.Model.FindEntityType(typeof(TEntity))
        ?? throw new InvalidOperationException($"{typeof(TEntity).Name} is not mapped in the EF Core model.");

    protected IReadOnlyList<IProperty> KeyProperties => EntityType.FindPrimaryKey()?.Properties
        ?? throw new InvalidOperationException($"{typeof(TEntity).Name} has no primary key.");

    public virtual bool IsKeyGenerated => KeyProperties.Any(p => p.ValueGenerated == ValueGenerated.OnAdd);

    public virtual ValueTask<TEntity?> FindAsync(object[] keyValues, CancellationToken ct = default) => Set.FindAsync(keyValues, ct);

    public virtual async Task<bool> ExistsAsync(object[] keyValues, CancellationToken ct = default) =>
        await Set.FindAsync(keyValues, ct) is not null;

    public virtual Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(predicate, ct);

    public virtual async Task<IReadOnlyList<TEntity>> ListAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken ct = default) =>
        predicate is null ? await Set.ToListAsync(ct) : await Set.Where(predicate).ToListAsync(ct);

    public virtual async Task AddAsync(TEntity entity, CancellationToken ct = default) => await Set.AddAsync(entity, ct);

    public virtual void Update(TEntity entity) => Set.Update(entity);

    public virtual void Remove(TEntity entity) => Set.Remove(entity);

    public virtual object?[] GetKey(object source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return KeyProperties.Select(p => Normalize(Read(source, p.Name))).ToArray();
    }

    public virtual TEntity CreateFrom(object source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var entity = (TEntity)(Activator.CreateInstance(typeof(TEntity), nonPublic: true)
            ?? throw new InvalidOperationException($"{typeof(TEntity).Name} needs a parameterless constructor."));
        CopyValues(entity, source, includeKey: true);
        return entity;
    }

    public virtual void UpdateFrom(TEntity entity, object source)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(source);

        CopyValues(entity, source, includeKey: false);

        if (Read(source, nameof(IRowVersioned.RowVersion)) is byte[] { Length: > 0 } rowVersion)
        {
            SetExpectedRowVersion(entity, rowVersion);
        }
    }

    public virtual void SetExpectedRowVersion(TEntity entity, byte[] rowVersion)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(rowVersion);

        var property = EntityType.GetProperties().FirstOrDefault(p => p.IsConcurrencyToken && p.ClrType == typeof(byte[]));
        if (property is not null)
        {
            Context.Entry(entity).Property(property.Name).OriginalValue = rowVersion;
        }
    }

    protected virtual void CopyValues(TEntity entity, object source, bool includeKey)
    {
        foreach (var property in EntityType.GetProperties())
        {
            if (property.PropertyInfo is not { CanWrite: true } target
                || (!includeKey && property.IsPrimaryKey())
                || property.ValueGenerated != ValueGenerated.Never
                || IsAuditProperty(property.Name))
            {
                continue;
            }

            var sourceProperty = SourceProperty(source.GetType(), property.Name);
            if (sourceProperty is null)
            {
                continue;
            }

            var value = Normalize(sourceProperty.GetValue(source));
            if (value is null && !property.IsNullable)
            {
                continue;
            }

            target.SetValue(entity, value);
        }
    }

    private static bool IsAuditProperty(string name) =>
        typeof(IAuditableEntity).IsAssignableFrom(typeof(TEntity))
        && name is nameof(IAuditableEntity.LastUpdateUserId) or nameof(IAuditableEntity.LastUpdateDt);

    private static object? Normalize(object? value) => value switch
    {
        string text when string.IsNullOrWhiteSpace(text) => null,
        string text => text.Trim(),
        _ => value
    };

    private static object? Read(object source, string name) => SourceProperty(source.GetType(), name)?.GetValue(source);

    private static PropertyInfo? SourceProperty(Type type, string name) =>
        SourceProperties.GetOrAdd((type, name), key =>
            key.Type.GetProperty(key.Name, BindingFlags.Public | BindingFlags.Instance) is { CanRead: true } p ? p : null);
}
