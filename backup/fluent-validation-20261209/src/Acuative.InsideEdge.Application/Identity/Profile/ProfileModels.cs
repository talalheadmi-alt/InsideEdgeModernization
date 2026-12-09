using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity.Profile;

/// <summary>An employee's phone number as stored in dbo.emp_phone_num.</summary>
public sealed record EmployeePhone(int PhoneId, string? TypeCode, string? TypeName, string Number, string? Extension, byte[] RowVersion);

/// <summary>The employee record read for the profile page.</summary>
public sealed record EmployeeProfile(
    int EmployeeId,
    string FirstName,
    string LastName,
    string? LanId,
    string? Email,
    string? TitleCode,
    string? TitleName,
    string? DepartmentCode,
    string? DepartmentName,
    ProfileAddress Address,
    IReadOnlyList<EmployeePhone> Phones);

public sealed record ProfileAddress(string? Line1, string? Line2, string? City, string? State, string? Zip, string? Country);

public sealed record ProfilePhone(int PhoneId, string? TypeCode, string? TypeName, string Number, string? Extension, byte[] RowVersion);

/// <summary>GET /api/me/profile.</summary>
public sealed record ProfileResponse(
    int EmployeeId,
    string FirstName,
    string LastName,
    string FullName,
    string DisplayName,
    string? LanId,
    string? Email,
    string? TitleCode,
    string? TitleName,
    string? DepartmentCode,
    string? DepartmentName,
    ProfileAddress Address,
    IReadOnlyList<ProfilePhone> Phones,
    AuthenticationMode AuthenticationMode,
    DateTime? PreviousLoginAt,
    string? PreviousLoginIpAddress);

/// <summary>One phone change. Only the number and the extension can change; the type stays as it is.</summary>
public sealed class UpdatePhoneRequest
{
    public int PhoneId { get; set; }

    public string? Number { get; set; }

    public string? Extension { get; set; }

    public byte[]? RowVersion { get; set; }
}

/// <summary>PUT /api/me/profile: the caller's own phone numbers.</summary>
public sealed class UpdateProfileRequest
{
    public List<UpdatePhoneRequest> Phones { get; set; } = [];
}

/// <summary>A validated phone change handed to the repository.</summary>
public sealed record PhoneChange(int PhoneId, string Number, string? Extension, byte[] RowVersion);
