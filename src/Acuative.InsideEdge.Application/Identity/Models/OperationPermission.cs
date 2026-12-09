using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record OperationPermission(int OperationId, int MenuId, string MenuName, string OperationName, PermissionLevel Level);
