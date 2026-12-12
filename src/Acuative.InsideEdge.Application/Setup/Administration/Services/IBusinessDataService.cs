using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;
namespace Acuative.InsideEdge.Application.Setup.Administration.Services;

/// <summary>Business Data Maintenance (legacy menu "BusinessData Maintenance", form "Xml Maintenance").</summary>
public interface IBusinessDataService
{
    Task<IReadOnlyList<BusinessDataRootDto>> GetRootsAsync(CancellationToken ct = default);

    /// <summary>Not found when the root does not exist.</summary>
    Task<Result<BusinessDataRootDetailDto>> GetRootAsync(string name, CancellationToken ct = default);

    /// <summary>Replaces one root; no rows removes it (or stores nothing for a new root).</summary>
    Task<Result<BusinessDataRootDetailDto>> SaveRootAsync(string name, SaveBusinessDataRootRequest request, CancellationToken ct = default);
}
