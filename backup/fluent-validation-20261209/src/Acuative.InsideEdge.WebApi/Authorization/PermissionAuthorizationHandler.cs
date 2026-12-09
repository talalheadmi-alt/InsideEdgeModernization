using System.Globalization;
using System.Security.Claims;
using Acuative.InsideEdge.Application.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Acuative.InsideEdge.WebApi.Authorization;

internal sealed class PermissionAuthorizationHandler(IPermissionService permissions) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (!int.TryParse(context.User.FindFirstValue(JwtRegisteredClaimNames.Sub), NumberStyles.None, CultureInfo.InvariantCulture, out var employeeId))
        {
            return;
        }

        var level = requirement.OperationName is null
            ? await permissions.GetFormLevelAsync(employeeId, requirement.MenuName)
            : await permissions.GetOperationLevelAsync(employeeId, requirement.MenuName, requirement.OperationName);

        if (level >= requirement.MinimumLevel)
        {
            context.Succeed(requirement);
        }
    }
}
