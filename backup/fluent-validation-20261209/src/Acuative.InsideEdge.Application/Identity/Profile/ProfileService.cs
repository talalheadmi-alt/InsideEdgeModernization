using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Identity.Profile;

public interface IProfileService
{
    Task<Result<ProfileResponse>> GetAsync(CancellationToken ct = default);

    Task<Result<ProfileResponse>> UpdatePhonesAsync(UpdateProfileRequest request, CancellationToken ct = default);
}

/// <summary>The signed-in employee's own profile. Only phone numbers can be changed here; everything else stays in WinForms.</summary>
public sealed class ProfileService(
    IProfileRepository profiles,
    IEmployeeAccountRepository accounts,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IProfileService
{
    public const int NumberMaxLength = 20;
    public const int ExtensionMaxLength = 10;

    public static readonly Error PhoneNotFound = Error.NotFound("record.not_found", "A phone number was not found on your employee record.");

    public async Task<Result<ProfileResponse>> GetAsync(CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var profile = await profiles.GetAsync(employeeId, ct);
        if (profile is null)
        {
            return AuthErrors.NotAuthenticated;
        }

        var previousLogin = await accounts.GetPreviousLoginAsync(employeeId, ct);
        return ToResponse(profile, currentUser.AuthenticationMode ?? AuthenticationMode.InsidEdge, previousLogin);
    }

    public async Task<Result<ProfileResponse>> UpdatePhonesAsync(UpdateProfileRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (currentUser.EmployeeId is not { } employeeId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var errors = new Dictionary<string, string[]>();
        var changes = new List<PhoneChange>();
        var phones = request.Phones ?? [];
        for (var i = 0; i < phones.Count; i++)
        {
            var phone = phones[i];
            var number = phone.Number?.Trim() ?? string.Empty;
            var extension = string.IsNullOrWhiteSpace(phone.Extension) ? null : phone.Extension.Trim();

            if (number.Length == 0)
            {
                errors[$"Phones[{i}].Number"] = ["Enter the phone number."];
            }
            else if (number.Length > NumberMaxLength)
            {
                errors[$"Phones[{i}].Number"] = [$"Use at most {NumberMaxLength} characters."];
            }

            if (extension is { Length: > ExtensionMaxLength })
            {
                errors[$"Phones[{i}].Extension"] = [$"Use at most {ExtensionMaxLength} characters."];
            }

            if (phone.RowVersion is not { Length: > 0 })
            {
                return GenericErrors.RowVersionRequired;
            }

            changes.Add(new PhoneChange(phone.PhoneId, number, extension, phone.RowVersion));
        }

        if (errors.Count > 0)
        {
            return Error.Validation("validation.failed", "One or more fields are invalid.", errors);
        }

        if (changes.Select(c => c.PhoneId).Distinct().Count() != changes.Count)
        {
            return Error.Validation("validation.failed", "A phone number is listed twice.");
        }

        if (changes.Count > 0)
        {
            if (!await profiles.StagePhoneChangesAsync(employeeId, changes, ct))
            {
                return PhoneNotFound;
            }

            try
            {
                await unitOfWork.SaveChangesAsync(ct);
            }
            catch (ConcurrencyConflictException)
            {
                return GenericErrors.ConcurrencyConflict;
            }
        }

        return await GetAsync(ct);
    }

    private static ProfileResponse ToResponse(EmployeeProfile profile, AuthenticationMode mode, Models.LoginHistoryEntry? previousLogin)
    {
        var first = Capitalize(profile.FirstName);
        var last = Capitalize(profile.LastName);
        return new ProfileResponse(
            profile.EmployeeId,
            first,
            last,
            $"{last}, {first}",
            $"{first} {last}".Trim(),
            profile.LanId,
            profile.Email,
            profile.TitleCode,
            profile.TitleName,
            profile.DepartmentCode,
            profile.DepartmentName,
            profile.Address,
            profile.Phones.Select(p => new ProfilePhone(p.PhoneId, p.TypeCode, p.TypeName, p.Number, p.Extension, p.RowVersion)).ToList(),
            mode,
            previousLogin?.LoggedInAt,
            previousLogin?.IpAddress);
    }

    private static string Capitalize(string value)
    {
        var text = value.Trim();
        return text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..].ToLowerInvariant();
    }
}
