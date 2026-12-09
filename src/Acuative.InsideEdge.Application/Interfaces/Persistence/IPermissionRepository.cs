using Acuative.InsideEdge.Application.Identity.Models;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

public interface IPermissionRepository
{
    Task<IReadOnlyList<MenuPermission>> GetMenuPermissionsAsync(int employeeId, CancellationToken ct = default);

    Task<IReadOnlyList<OperationPermission>> GetOperationPermissionsAsync(int employeeId, CancellationToken ct = default);
}
