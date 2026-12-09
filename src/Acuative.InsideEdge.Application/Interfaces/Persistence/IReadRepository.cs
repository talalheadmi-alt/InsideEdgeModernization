using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

public interface IReadRepository<TEntity> where TEntity : class
{
    Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default)
        where TDto : class;

    Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default)
        where TDto : class;
}
