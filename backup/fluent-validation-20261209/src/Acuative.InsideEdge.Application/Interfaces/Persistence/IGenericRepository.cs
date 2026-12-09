using System.Linq.Expressions;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

public interface IGenericRepository<TEntity> where TEntity : class
{
    bool IsKeyGenerated { get; }

    ValueTask<TEntity?> FindAsync(object[] keyValues, CancellationToken ct = default);

    Task<bool> ExistsAsync(object[] keyValues, CancellationToken ct = default);

    Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default);

    Task<IReadOnlyList<TEntity>> ListAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken ct = default);

    Task AddAsync(TEntity entity, CancellationToken ct = default);

    void Update(TEntity entity);

    void Remove(TEntity entity);

    object?[] GetKey(object source);

    TEntity CreateFrom(object source);

    void UpdateFrom(TEntity entity, object source);

    void SetExpectedRowVersion(TEntity entity, byte[] rowVersion);
}
