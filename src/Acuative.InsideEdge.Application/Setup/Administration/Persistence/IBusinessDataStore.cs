using Acuative.InsideEdge.Application.Setup.Administration.Contracts;

namespace Acuative.InsideEdge.Application.Setup.Administration.Persistence;

/// <summary>The business data file (legacy BusinessData.xml). Not a database table.</summary>
public interface IBusinessDataStore
{
    /// <summary>Every root in file order with its rows.</summary>
    Task<IReadOnlyList<BusinessDataRootDetailDto>> ReadAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Replaces the rows of one root (name compared case-insensitively). An existing root keeps its position, an unknown
    /// root is appended, and an empty list removes the root.
    /// </summary>
    Task ReplaceRootAsync(string name, IReadOnlyList<BusinessDataRowDto> rows, CancellationToken ct = default);
}
