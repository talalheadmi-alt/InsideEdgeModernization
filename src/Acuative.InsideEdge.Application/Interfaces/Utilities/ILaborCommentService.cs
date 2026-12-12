using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>Mass Update Labor Comments (legacy menu "UpdateLaborComments").</summary>
public interface ILaborCommentService
{
    Task<IReadOnlyList<UtilityCodeOption>> GetStatusesAsync(CancellationToken ct = default);

    Task<Result<IReadOnlyList<UtilityCodeOption>>> GetServiceTypesAsync(int? clientId, string? contractCode, CancellationToken ct = default);

    Task<Result<IReadOnlyList<LaborCommentTicketDto>>> GetTicketsAsync(LaborCommentSearch search, CancellationToken ct = default);

    Task<Result<UpdateLaborCommentsResult>> UpdateAsync(UpdateLaborCommentsRequest request, CancellationToken ct = default);
}
