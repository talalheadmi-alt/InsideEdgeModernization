using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity;

public interface IPermissionService
{
    Task<UserPermissions> GetAsync(int employeeId, CancellationToken ct = default);

    Task<PermissionLevel> GetFormLevelAsync(int employeeId, string menuName, CancellationToken ct = default);

    Task<PermissionLevel> GetOperationLevelAsync(int employeeId, string menuName, string operationName, CancellationToken ct = default);
}
