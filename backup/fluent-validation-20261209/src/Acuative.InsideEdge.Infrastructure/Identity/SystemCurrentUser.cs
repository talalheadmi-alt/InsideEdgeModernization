using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.Extensions.Configuration;

namespace Acuative.InsideEdge.Infrastructure.Identity;

public sealed class SystemCurrentUser(IConfiguration configuration) : ICurrentUser
{
    public int? EmployeeId { get; } = configuration.GetValue<int?>("SystemUser:EmployeeId");

    public AuthenticationMode? AuthenticationMode => null;

    public string? IpAddress => null;
}
