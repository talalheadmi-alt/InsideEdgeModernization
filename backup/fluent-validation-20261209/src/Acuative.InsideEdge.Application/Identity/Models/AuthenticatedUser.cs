using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record AuthenticatedUser(
    int EmployeeId,
    string FullName,
    string DisplayName,
    string? Email,
    string? DepartmentId,
    AuthenticationMode AuthenticationMode,
    bool PasswordChangeRequired);
