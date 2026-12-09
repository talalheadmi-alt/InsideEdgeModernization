using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Caching;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity;

public sealed class PermissionService(IPermissionRepository repository, ICacheService cache) : IPermissionService
{
    public const string CacheTag = PermissionCache.PermissionTag;
    public static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    private static readonly string[] Tags = [CacheTag];

    public Task<UserPermissions> GetAsync(int employeeId, CancellationToken ct = default) =>
        cache.GetOrCreateAsync(
            PermissionCache.KeyFor(employeeId),
            async token => new UserPermissions(
                await repository.GetMenuPermissionsAsync(employeeId, token),
                await repository.GetOperationPermissionsAsync(employeeId, token)),
            CacheDuration,
            Tags,
            ct);

    public async Task<PermissionLevel> GetFormLevelAsync(int employeeId, string menuName, CancellationToken ct = default) =>
        (await GetAsync(employeeId, ct)).GetFormLevel(menuName);

    public async Task<PermissionLevel> GetOperationLevelAsync(int employeeId, string menuName, string operationName, CancellationToken ct = default) =>
        (await GetAsync(employeeId, ct)).GetOperationLevel(menuName, operationName);
}
