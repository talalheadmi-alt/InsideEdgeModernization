using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

/// <summary>
/// A <see cref="DapperReadRepository{TEntity}"/> whose <typeparamref name="TRow"/> rows carry display values the table
/// does not hold (client, employee and last updater names, code descriptions). The generic page and the keyed read call
/// <see cref="EnrichAsync"/> with the rows they return, so a derived repository implements only that method.
/// Derived repositories are registered as <c>IReadRepository&lt;TEntity&gt;</c> automatically, like any DapperReadRepository.
/// </summary>
public abstract class EnrichedReadRepository<TEntity, TRow>(AppDbContext context, IDapperContext dapper)
    : DapperReadRepository<TEntity>(context, dapper)
    where TEntity : class
    where TRow : class
{
    public override async Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default)
    {
        var page = await base.GetPageAsync<TDto>(request, ct);
        if (page.IsSuccess && page.Value.Items is IReadOnlyList<TRow> { Count: > 0 } rows)
        {
            await EnrichAsync(rows, ct);
        }

        return page;
    }

    public override async Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class
    {
        var dto = await base.GetByKeyAsync<TDto>(keyValues, ct);
        if (dto is TRow row)
        {
            await EnrichAsync([row], ct);
        }

        return dto;
    }

    /// <summary>Sets the display values of the rows read (never called with no rows).</summary>
    protected abstract Task EnrichAsync(IReadOnlyList<TRow> rows, CancellationToken ct);
}
