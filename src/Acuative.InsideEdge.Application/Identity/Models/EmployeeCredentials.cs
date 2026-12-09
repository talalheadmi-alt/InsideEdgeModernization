namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record EmployeeCredentials(
    int EmployeeId,
    string? Email,
    string? WebPassword,
    string? TemporaryPassword,
    DateTime? PasswordExpiresAt,
    DateTime? TemporaryPasswordExpiresAt);
