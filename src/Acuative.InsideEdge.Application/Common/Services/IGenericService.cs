using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Common.Services;

public interface IGenericService<TEntity, TDto, TCreate, TUpdate>
    where TEntity : class
    where TDto : class
    where TCreate : class
    where TUpdate : class
{
    Task<Result<PagedResult<TDto>>> GetPageAsync(PageRequest request, CancellationToken ct = default);

    Task<Result<TDto>> GetAsync(object[] key, CancellationToken ct = default);

    Task<Result<TDto>> CreateAsync(TCreate request, CancellationToken ct = default);

    Task<Result<TDto>> UpdateAsync(object[] key, TUpdate request, CancellationToken ct = default);

    Task<Result> DeleteAsync(object[] key, byte[]? rowVersion, CancellationToken ct = default);
}
