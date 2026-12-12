using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Notifications;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.Domain.Setup.Administration;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>In-memory legacy employee tables of the Employees screen: the lookups, one stored employee and the writes.</summary>
internal sealed class EmployeeFakeDb : IEmployeeQueries, IEmployeeStore
{
    public static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 9, 1];

    public List<EmployeeTypeLookup> Types { get; } =
    [
        new("ACC", "ACCOUNTING", "N", "N"),
        new("RA", "RESOURCE ALLOCATION", "N", "Y"),
        new("TECH", "TECHNICIAN", "Y", "Y")
    ];

    public List<EmploymentTypeLookup> EmploymentTypes { get; } =
    [
        new("CFT", "CONSULTANT FULL-TIME", "Y", "OFFICE", "N"),
        new("FD", "FIELD DEPOT", "Y", "TECH", "N"),
        new("FT", "STANDARD TECH", "N", "TECH", "N"),
        new("FT2", "TIER II TECH", "Y", "TECH", "Y"),
        new("RFT", "REGULAR FULL-TIME", "N", "OFFICE", "N")
    ];

    public List<EmployeeCodeOption> Titles { get; } = [new("ENG", "ENGINEER")];

    public List<EmployeeCodeOption> Departments { get; } = [new("IT", "INFORMATION TECHNOLOGY")];

    public List<EmployeeCodeOption> Offices { get; } = [new("FS", "ACUATIVE CORP (USA)")];

    public List<EmployeeCodeOption> GpsSources { get; } = [new("N", "None"), new("MD", "Mobile Device"), new("V", "Vehicle")];

    public List<EmployeeReasonOption> Reasons { get; } = [new("JR", "JOB ROLE CHANGE", "N"), new("TERM", "TERMINATION", "Y")];

    /// <summary>Active employees with a type (the Reports To list).</summary>
    public List<EmployeeReportsToOption> ActiveEmployees { get; } = [new(100, "BOSS, BIG", "EXECUTIVE")];

    public Dictionary<int, EmployeeDto> Employees { get; } = new() { [7] = StoredTechnician() };

    /// <summary>LAN ID -> the active employee that uses it.</summary>
    public Dictionary<string, EmployeeReportsToOption> LanIds { get; } = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<(string Last, string First)> Names { get; } = [];

    public List<EmployeeHistoryDto> History { get; } = [];

    /// <summary>The skill rows the Skill Codes tab reads (the test shares them with its repository).</summary>
    public List<EmployeeSkillAssignment> SkillRows { get; set; } = [];

    public List<EmployeeCreditCardDto> Cards { get; } = [];

    public List<EmployeeCodeOption> CardTypes { get; } = [new("MC", "MC"), new("TEX", "TEXACO")];

    public List<EmployeeSaveValues> Saved { get; } = [];

    public List<(int EmployeeId, EmployeeCreditCardValues Values, byte[]? RowVersion, string Action)> CardWrites { get; } = [];

    public Exception? SaveException { get; set; }

    public int NextEmployeeId { get; set; } = 9001;

    public (EmployeeListFilter Filter, string? SortBy, bool Descending, int Page, int PageSize)? LastSearch { get; private set; }

    public (int? EmployeeId, string? Last, string? First)? LastReportsToSearch { get; private set; }

    public static EmployeeDto StoredTechnician() => new()
    {
        EmployeeId = 7,
        LastName = "DOE",
        FirstName = "JOHN",
        EmployeeTypeCode = "TECH",
        EmploymentTypeCode = "FT",
        OfficeCode = "FS",
        Region = 10,
        DispatchZone = 1,
        Company = "ACUATIVE",
        Address1 = "1 MAIN ST",
        City = "IRVINE",
        State = "CA",
        Zip = "926181234",
        Country = "US",
        Email = "jdoe@acuative.com",
        PayrollEmail = "pay@acuative.com",
        LanId = "JDOE",
        HireDate = new DateTime(2020, 1, 15),
        ActiveIndicator = "Y",
        ConsultantIndicator = "N",
        ShipToHoldIndicator = "Y",
        GpsSourceCode = "MD",
        WarehouseId = 600,
        LastUpdateUserId = 1,
        LastUpdateDate = new DateTime(2026, 1, 1),
        RowVersion = Version
    };

    public Task<PagedResult<EmployeeListItemDto>> SearchAsync(
        EmployeeListFilter filter, string? sortBy, bool descending, int page, int pageSize, CancellationToken ct = default)
    {
        LastSearch = (filter, sortBy, descending, page, pageSize);
        return Task.FromResult(new PagedResult<EmployeeListItemDto>([], page, pageSize, 0));
    }

    public Task<EmployeeDto?> FindAsync(int employeeId, CancellationToken ct = default) => Task.FromResult(Employees.GetValueOrDefault(employeeId));

    public Task<bool> ExistsAsync(int employeeId, CancellationToken ct = default) => Task.FromResult(Employees.ContainsKey(employeeId));

    public Task<bool> NameExistsAsync(string lastName, string firstName, CancellationToken ct = default) =>
        Task.FromResult(Names.Contains((lastName, firstName)));

    public Task<EmployeeReportsToOption?> FindLanIdConflictAsync(int employeeId, string lanId, CancellationToken ct = default) =>
        Task.FromResult(LanIds.TryGetValue(lanId, out var owner) && owner.EmployeeId != employeeId ? owner : null);

    public Task<IReadOnlyList<EmployeeHistoryDto>> GetHistoryAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EmployeeHistoryDto>>(History.Where(h => h.EmployeeId == employeeId).ToList());

    public Task<IReadOnlyList<EmployeeTypeLookup>> GetEmployeeTypesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<EmployeeTypeLookup>>(Types);

    public Task<IReadOnlyList<EmploymentTypeLookup>> GetEmploymentTypesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EmploymentTypeLookup>>(EmploymentTypes);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetTitlesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<EmployeeCodeOption>>(Titles);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetDepartmentsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<EmployeeCodeOption>>(Departments);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetOfficesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<EmployeeCodeOption>>(Offices);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetGpsSourcesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<EmployeeCodeOption>>(GpsSources);

    public Task<IReadOnlyList<EmployeeReasonOption>> GetReasonCodesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<EmployeeReasonOption>>(Reasons);

    public Task<IReadOnlyList<EmployeeReportsToOption>> SearchReportsToAsync(
        int? employeeId, string? lastNamePrefix, string? firstNamePrefix, int take, CancellationToken ct = default)
    {
        LastReportsToSearch = (employeeId, lastNamePrefix, firstNamePrefix);
        return Task.FromResult<IReadOnlyList<EmployeeReportsToOption>>(
            ActiveEmployees.Where(e => employeeId is null || e.EmployeeId == employeeId).Take(take).ToList());
    }

    public Task<IReadOnlyList<EmployeeSkillDto>> GetSkillsAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EmployeeSkillDto>>(SkillRows.Where(r => r.EmployeeId == employeeId)
            .Select(r => new EmployeeSkillDto { SkillCode = r.SkillCode.Trim(), SkillDescription = r.SkillCode.Trim() + " SKILL", Proficiency = r.Proficiency, RowVersion = Version })
            .ToList());

    public Task<IReadOnlyList<EmployeeCreditCardDto>> GetCreditCardsAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EmployeeCreditCardDto>>(Cards.ToList());

    public Task<IReadOnlyList<EmployeeCodeOption>> GetCreditCardTypesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<EmployeeCodeOption>>(CardTypes);

    public Task<EmployeeSaveOutcome> SaveAsync(EmployeeSaveValues values, int userId, CancellationToken ct = default)
    {
        if (SaveException is not null)
        {
            throw SaveException;
        }

        Saved.Add(values);
        if (values.EmployeeId is { } existing)
        {
            return Task.FromResult(new EmployeeSaveOutcome(existing, values.WarehouseId));
        }

        var id = NextEmployeeId++;
        Employees[id] = new EmployeeDto
        {
            EmployeeId = id,
            LastName = values.LastName,
            FirstName = values.FirstName,
            EmployeeTypeCode = values.EmployeeTypeCode,
            ActiveIndicator = values.ActiveIndicator,
            WarehouseId = 5000,
            RowVersion = Version
        };
        return Task.FromResult(new EmployeeSaveOutcome(id, 5000));
    }

    public Task InsertCreditCardAsync(int employeeId, EmployeeCreditCardValues values, int userId, CancellationToken ct = default)
    {
        CardWrites.Add((employeeId, values, null, "insert:" + userId));
        Cards.Add(new EmployeeCreditCardDto
        {
            CreditCardTypeCode = values.TypeCode,
            CreditCardDescription = values.TypeCode,
            CreditCardNumber = values.Number,
            ExpireDate = values.ExpireDate,
            LastUpdateUserId = userId,
            RowVersion = Version
        });
        return Task.CompletedTask;
    }

    public Task UpdateCreditCardAsync(int employeeId, EmployeeCreditCardValues values, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        if (SaveException is not null)
        {
            throw SaveException;
        }

        CardWrites.Add((employeeId, values, rowVersion, "update:" + userId));
        var card = Cards.Single(c => c.CreditCardTypeCode == values.TypeCode && c.CreditCardNumber == values.Number);
        card.ExpireDate = values.ExpireDate;
        return Task.CompletedTask;
    }

    public Task DeleteCreditCardAsync(int employeeId, string typeCode, byte[] rowVersion, CancellationToken ct = default)
    {
        if (SaveException is not null)
        {
            throw SaveException;
        }

        CardWrites.Add((employeeId, new EmployeeCreditCardValues(typeCode, string.Empty, default), rowVersion, "delete"));
        Cards.RemoveAll(c => c.CreditCardTypeCode == typeCode);
        return Task.CompletedTask;
    }
}

/// <summary>Countries with the masks of the legacy address control, and their states.</summary>
internal sealed class EmployeeFakeAddresses : IWarehouseQueries
{
    public List<WarehouseCountryOption> Countries { get; } =
    [
        new("GB", "United Kingdom", "CCCCCCCCC", "9999999999999999999", "N"),
        new("US", "United States", "00000-9999", "(000) 000-0000", "Y")
    ];

    public List<WarehouseStateOption> States { get; } = [new("CA", "California", "US"), new("NY", "New York", "US")];

    public Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<WarehouseCountryOption>>(Countries);

    public Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<WarehouseStateOption>>(States.Where(s => country is null || s.Country == country).ToList());

    public Task<bool> IsActiveCountryAsync(string country, CancellationToken ct = default) => Task.FromResult(Countries.Any(c => c.CountryCode == country));

    public Task<EmployeeFacts?> FindEmployeeAsync(int empId, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<int?> FindOtherNonDepotWarehouseAsync(int empId, int? excludeWhseId, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<int> CountTestRoomsAsync(int parentWhseId, int? excludeWhseId, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<WarehouseFacts?> FindWarehouseAsync(int whseId, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<bool> BinExistsAsync(string rack, byte upright, string shelf, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<SubWarehouseDto>> GetSubWarehousesAsync(int parentWhseId, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<ParentWarehouseOption>> GetParentWarehousesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<WarehouseEmployeeOption>> GetEmployeesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<string>> GetBinRacksAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<byte>> GetBinUprightsAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<string>> GetBinShelvesAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<BinLocationOption>> GetBinLocationsAsync(string? rack, byte? upright, CancellationToken ct = default) =>
        throw new NotSupportedException();
}

/// <summary>Active regions and dispatch zones.</summary>
internal sealed class EmployeeFakeZones : IEmployeeSearchQueries
{
    public Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EmployeeSearchResult>>([]);

    public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EmployeeTypeOption>>([]);

    public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RegionOption>>([new RegionOption(1, "NORTHEAST"), new RegionOption(10, "CENTRAL")]);

    public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DispatchZoneOption>>([new DispatchZoneOption(0, "UNASSIGNED"), new DispatchZoneOption(1, "DISPATCH ZONE 1")]);
}

/// <summary>The form level of "Employee" and the operation rows of the user.</summary>
internal sealed class EmployeeFakePermissions : IPermissionService
{
    public PermissionLevel FormLevel { get; set; } = PermissionLevel.Update;

    public List<OperationPermission> Operations { get; } = [];

    public Task<UserPermissions> GetAsync(int employeeId, CancellationToken ct = default) => Task.FromResult(new UserPermissions([], Operations));

    public Task<PermissionLevel> GetFormLevelAsync(int employeeId, string menuName, CancellationToken ct = default) => Task.FromResult(FormLevel);

    public Task<PermissionLevel> GetOperationLevelAsync(int employeeId, string menuName, string operationName, CancellationToken ct = default) =>
        Task.FromResult(Operations.Where(o => o.MenuName == menuName && o.OperationName == operationName).Select(o => o.Level).DefaultIfEmpty(PermissionLevel.None).Max());
}

/// <summary>Active accounts (the employees that can receive a temporary password) and the password updates.</summary>
internal sealed class EmployeeFakeAccounts : IEmployeeAccountRepository
{
    public Dictionary<int, string?> ActiveEmails { get; } = new();

    public List<(LegacyPasswordUpdate Update, int EmployeeId, string? Cipher, PasswordLifetime Lifetime)> PasswordUpdates { get; } = [];

    public Task<EmployeeAccount?> FindActiveByIdAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult(ActiveEmails.TryGetValue(employeeId, out var email)
            ? new EmployeeAccount(employeeId, null, "Doe, Jane", "Jane Doe", "IT", null, email)
            : null);

    public Task<bool> UpdatePasswordAsync(LegacyPasswordUpdate update, int employeeId, string? newPasswordCipher, PasswordLifetime lifetime, CancellationToken ct = default)
    {
        PasswordUpdates.Add((update, employeeId, newPasswordCipher, lifetime));
        return Task.FromResult(true);
    }

    public Task<EmployeeAccount?> FindActiveByLanIdAsync(string lanId, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<EmployeeCredentials?> GetCredentialsAsync(int employeeId, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<DateTime> GetDatabaseTimeAsync(CancellationToken ct = default) => throw new NotSupportedException();

    public Task<string?> CheckPasswordRulesAsync(PasswordRuleCheck check, int employeeId, string? newPasswordCipher, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task AddLoginActivityAsync(LoginActivity activity, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<int> CountRecentFailedLoginsAsync(int employeeId, TimeSpan window, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<LoginHistoryEntry?> GetPreviousLoginAsync(int employeeId, CancellationToken ct = default) => throw new NotSupportedException();
}

internal sealed class EmployeeFixedPasswordGenerator : IPasswordGenerator
{
    public string GenerateTemporaryPassword() => "TEMP-PW-1";
}

internal sealed class EmployeeRecordingEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];

    public Exception? Failure { get; set; }

    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        Sent.Add(message);
        return Task.CompletedTask;
    }
}

/// <summary>The employee skill codes (emp_skill_set) of the skill tab tests; the other queries are not used.</summary>
internal sealed class EmployeeFakeSkillCatalog : IEmployeeSkillQueries
{
    public Task<IReadOnlyList<EmployeeSkillOption>> GetSkillsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EmployeeSkillOption>>(
            [new EmployeeSkillOption("ELE", "ELECTRICAL", "Y"), new EmployeeSkillOption("NET", "NETWORK", "Y"), new EmployeeSkillOption("OLD", "OLD SKILL", "N")]);

    public Task<PagedResult<EmployeeSkillAssignmentDto>> GetAssignmentsAsync(EmployeeSkillFilter filter, int page, int pageSize, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<SkillCandidateDto>> GetCandidatesAsync(EmployeeSkillFilter filter, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<int>> GetActiveEmployeeIdsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<EmployeeSearchResult?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) => throw new NotSupportedException();
}

/// <summary>Concurrency failure of the legacy procedures (RAISERROR 50010), as the stores report it.</summary>
internal static class EmployeeFailures
{
    public static ConcurrencyConflictException Concurrency() => new("The row was changed since it was read.");
}
