using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Interfaces.Identity;

public interface ICurrentUser
{
    int? EmployeeId { get; }
    AuthenticationMode? AuthenticationMode { get; }
    string? IpAddress { get; }
}
