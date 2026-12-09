using Acuative.InsideEdge.Application.Identity.Menus;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

/// <summary>Reads the legacy menu table (all rows, including inactive and hidden ones).</summary>
public interface IMenuRepository
{
    Task<IReadOnlyList<MenuEntry>> GetAllAsync(CancellationToken ct = default);
}
