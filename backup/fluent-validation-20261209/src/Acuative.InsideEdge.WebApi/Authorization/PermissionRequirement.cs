using Acuative.InsideEdge.Domain.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Acuative.InsideEdge.WebApi.Authorization;

internal sealed record PermissionRequirement(string MenuName, string? OperationName, PermissionLevel MinimumLevel)
    : IAuthorizationRequirement;
