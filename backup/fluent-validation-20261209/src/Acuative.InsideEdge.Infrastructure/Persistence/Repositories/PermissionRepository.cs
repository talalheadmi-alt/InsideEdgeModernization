using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.Infrastructure.Persistence.Legacy;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

public sealed class PermissionRepository(AppDbContext context) : IPermissionRepository
{
    private const int UpdateRank = 0;
    private const int ViewRank = 1;
    private const int NoneRank = 2;

    public async Task<IReadOnlyList<MenuPermission>> GetMenuPermissionsAsync(int employeeId, CancellationToken ct = default)
    {
        var rows = await (
                from roleEmployee in context.Set<LegacyRoleEmployee>()
                join permission in context.Set<LegacyRoleOperationPermission>() on roleEmployee.RoleId equals permission.RoleId
                join operation in context.Set<LegacyOperation>() on permission.OperationId equals operation.OperationId
                join menu in context.Set<LegacyMenu>() on operation.MenuId equals (short?)menu.MenuId
                where roleEmployee.EmployeeId == employeeId
                      && menu.MenuName == operation.OperationName
                      && menu.ActiveInd == ActiveFlag.Yes
                      && menu.DisplayInd == ActiveFlag.Yes
                group permission.PermissionInd by new { menu.MenuId, menu.ParentMenuId, menu.MenuName, menu.DisplayMenuName } into grouped
                select new
                {
                    grouped.Key.MenuId,
                    grouped.Key.ParentMenuId,
                    grouped.Key.MenuName,
                    grouped.Key.DisplayMenuName,
                    Rank = grouped.Min(code => code == LegacyPermissionCode.Update ? UpdateRank : code == LegacyPermissionCode.View ? ViewRank : NoneRank)
                })
            .OrderBy(row => row.DisplayMenuName)
            .ThenBy(row => row.MenuId)
            .ToListAsync(ct);

        return rows
            .Select(row => new MenuPermission(row.MenuId, row.ParentMenuId ?? 0, row.MenuName.Trim(), row.DisplayMenuName.Trim(), ToLevel(row.Rank)))
            .ToList();
    }

    public async Task<IReadOnlyList<OperationPermission>> GetOperationPermissionsAsync(int employeeId, CancellationToken ct = default)
    {
        var rows = await (
                from roleEmployee in context.Set<LegacyRoleEmployee>()
                join permission in context.Set<LegacyRoleOperationPermission>() on roleEmployee.RoleId equals permission.RoleId
                join operation in context.Set<LegacyOperation>() on permission.OperationId equals operation.OperationId
                join menu in context.Set<LegacyMenu>() on operation.MenuId equals (short?)menu.MenuId
                where roleEmployee.EmployeeId == employeeId
                group permission.PermissionInd by new { operation.OperationId, menu.MenuId, menu.MenuName, operation.OperationName } into grouped
                select new
                {
                    grouped.Key.OperationId,
                    grouped.Key.MenuId,
                    grouped.Key.MenuName,
                    grouped.Key.OperationName,
                    Rank = grouped.Min(code => code == LegacyPermissionCode.Update ? UpdateRank : code == LegacyPermissionCode.View ? ViewRank : NoneRank)
                })
            .OrderBy(row => row.MenuName)
            .ThenBy(row => row.OperationName)
            .ToListAsync(ct);

        return rows
            .Select(row => new OperationPermission(row.OperationId, row.MenuId, row.MenuName.Trim(), row.OperationName.Trim(), ToLevel(row.Rank)))
            .ToList();
    }

    private static PermissionLevel ToLevel(int rank) => rank switch
    {
        UpdateRank => PermissionLevel.Update,
        ViewRank => PermissionLevel.View,
        _ => PermissionLevel.None
    };
}
