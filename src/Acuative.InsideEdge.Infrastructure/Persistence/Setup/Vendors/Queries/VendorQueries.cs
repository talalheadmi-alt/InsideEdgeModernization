using System.Linq.Expressions;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Persistence;
using Acuative.InsideEdge.Domain.Setup.Clients;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Acuative.InsideEdge.Domain.Setup.Vendors;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Vendors.Queries;

/// <summary>
/// LINQ queries of the Vendor screen and its Vendor Employee and Vendor Contact popups over the legacy vendor,
/// vndr_type, terms_of_billing, vndr_emp, employee, emp_emp_type, contact, vndr_contact, contact_phone_num and country
/// tables (shared with the running WinForms application; no schema change). The writes are the statements of
/// usp_vendor_i_u_vndr_emp, usp_vendor_i_u_vendor_contacts and usp_contact_phone_num, matching curr_timestamp where
/// the legacy procedure does. String values are cut to the lengths the earlier parameters had, so over-long input is
/// stored truncated as before.
/// </summary>
public sealed class VendorQueries(AppDbContext context) : IVendorQueries, IVendorStore
{
    /// <summary>The order contact types (O-*): the legacy ContactScreen shows them on the order screen only.</summary>
    private static readonly string[] OrderContactTypes = ["O-P", "O-T", "O-R"];

    /// <summary>The employee types of a vendor technician.</summary>
    private static readonly string[] TechnicianTypes = ["TECH", "TS"];

    private IQueryable<Employee> Employees => context.Set<Employee>();

    private IQueryable<EmployeeEmployeeType> EmployeeTypes => context.Set<EmployeeEmployeeType>();

    private IQueryable<VendorEmployee> VendorEmployees => context.Set<VendorEmployee>();

    private IQueryable<Contact> Contacts => context.Set<Contact>();

    private IQueryable<ContactPhone> Phones => context.Set<ContactPhone>();

    // ---- Vendor form ----

    public Task<CountryMaskFacts?> FindCountryAsync(string country, CancellationToken ct = default)
    {
        var code = Truncate(country, 3);
        return context.Set<Country>()
            .Where(c => c.CountryCode == code)
            .Select(c => new CountryMaskFacts(
                c.CountryCode.TrimEnd(),
                c.ZipMask!.TrimEnd() == "" ? null : c.ZipMask.TrimEnd(),
                c.PhoneMask!.TrimEnd() == "" ? null : c.PhoneMask.TrimEnd(),
                c.UsTerritoryInd!.TrimEnd() == "" ? null : c.UsTerritoryInd.TrimEnd(),
                c.ActiveInd == "Y"))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<VendorCodeOption>> GetVendorTypesAsync(CancellationToken ct = default) =>
        await context.Set<VndrType>()
            .Where(t => t.ActiveInd == "Y")
            .OrderBy(t => t.VndrTypeDesc)
            .Select(t => new VendorCodeOption(t.VndrTypeCd.TrimEnd(), t.VndrTypeDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<VendorCodeOption>> GetTermsAsync(CancellationToken ct = default) =>
        await context.Set<TermsOfBilling>()
            .Where(t => t.ActiveInd == "Y")
            .OrderBy(t => t.TermsCd)
            .Select(t => new VendorCodeOption(t.TermsCd.TrimEnd(), t.TermsCdDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyDictionary<string, string>> GetVendorTypeNamesAsync(CancellationToken ct = default) =>
        ToDictionary(await context.Set<VndrType>()
            .Select(t => new VendorCodeOption(t.VndrTypeCd.TrimEnd(), t.VndrTypeDesc.TrimEnd()))
            .ToListAsync(ct));

    public async Task<IReadOnlyDictionary<string, string>> GetTermsNamesAsync(CancellationToken ct = default) =>
        ToDictionary(await context.Set<TermsOfBilling>()
            .Select(t => new VendorCodeOption(t.TermsCd.TrimEnd(), t.TermsCdDesc.TrimEnd()))
            .ToListAsync(ct));

    public Task<string?> FindVendorTypeAsync(int vndrId, CancellationToken ct = default) =>
        context.Set<Vendor>()
            .Where(v => v.VndrId == vndrId)
            .Select(v => (string?)v.VndrTypeCd.TrimEnd())
            .SingleOrDefaultAsync(ct);

    public Task<int> CountEmployeesAsync(int vndrId, CancellationToken ct = default) =>
        VendorEmployees.CountAsync(e => e.VendorId == vndrId, ct);

    // ---- Vendor employees ----

    public async Task<IReadOnlyList<VendorEmployeeDto>> GetEmployeesAsync(int vndrId, CancellationToken ct = default) =>
        await (from assignment in VendorEmployees
               join employee in Employees on assignment.EmployeeId equals employee.EmployeeId into matches
               from employee in matches.DefaultIfEmpty()
               where assignment.VendorId == vndrId
               orderby assignment.EmployeeId
               select new VendorEmployeeDto(
                   assignment.VendorId,
                   assignment.EmployeeId,
                   employee!.LastName.TrimEnd(),
                   employee.FirstName.TrimEnd(),
                   EmployeeTypes
                       .Where(t => t.EmployeeId == assignment.EmployeeId)
                       .OrderBy(t => TechnicianTypes.Contains(t.EmployeeTypeCode) ? 0 : 1)
                       .ThenBy(t => t.EmployeeTypeCode)
                       .Select(t => t.EmployeeTypeCode.TrimEnd())
                       .FirstOrDefault(),
                   assignment.LastUpdateUserId,
                   assignment.LastUpdateDateTime,
                   Employees
                       .Where(u => u.EmployeeId == assignment.LastUpdateUserId)
                       .Select(u => u.EmployeeId.ToString() + " - " + u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd())
                       .FirstOrDefault(),
                   assignment.RowVersion))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<VendorEmployeeCandidate>> GetEmployeeCandidatesAsync(CancellationToken ct = default) =>
        await Employees
            .Where(EligibleEmployee())
            .OrderBy(e => e.EmployeeId)
            .Select(e => new VendorEmployeeCandidate(
                e.EmployeeId,
                e.LastName.TrimEnd(),
                e.FirstName.TrimEnd(),
                EmployeeTypes
                    .Where(t => t.EmployeeId == e.EmployeeId && TechnicianTypes.Contains(t.EmployeeTypeCode))
                    .OrderBy(t => t.EmployeeTypeCode)
                    .Select(t => t.EmployeeTypeCode.TrimEnd())
                    .FirstOrDefault(),
                VendorEmployees
                    .Where(a => a.EmployeeId == e.EmployeeId)
                    .OrderBy(a => a.VendorId)
                    .Select(a => (int?)a.VendorId)
                    .FirstOrDefault()))
            .ToListAsync(ct);

    public Task<bool> IsEligibleEmployeeAsync(int empId, CancellationToken ct = default) =>
        Employees.Where(e => e.EmployeeId == empId).AnyAsync(EligibleEmployee(), ct);

    public Task<int?> FindVendorOfEmployeeAsync(int empId, CancellationToken ct = default) =>
        VendorEmployees
            .Where(a => a.EmployeeId == empId)
            .OrderBy(a => a.VendorId)
            .Select(a => (int?)a.VendorId)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<VendorEmployeeMatch>> FindVendorsByEmployeeAsync(int? empId, string? lastNamePrefix, CancellationToken ct = default)
    {
        // Kept as it behaves today (pending the owner's decision): the Dapper version failed with this exception whenever
        // the prefix was null, so the search by employee id alone has never returned rows.
        if (lastNamePrefix is null)
        {
            throw new InvalidOperationException("Member 'lastName' is an ICustomQueryParameter and cannot be null");
        }

        var pattern = Truncate(EscapeLike(lastNamePrefix) + "%", 40);
        var query = from assignment in VendorEmployees
                    join vendor in context.Set<Vendor>() on assignment.VendorId equals vendor.VndrId
                    join employee in Employees on assignment.EmployeeId equals employee.EmployeeId
                    select new { assignment, vendor, employee };
        if (empId is { } id)
        {
            query = query.Where(row => row.assignment.EmployeeId == id);
        }

        return await query
            .Where(row => EF.Functions.Like(row.employee.LastName, pattern, "\\"))
            .OrderBy(row => row.employee.LastName)
            .ThenBy(row => row.employee.FirstName)
            .ThenBy(row => row.vendor.VndrName)
            .Take(200)
            .Select(row => new VendorEmployeeMatch(
                row.vendor.VndrId,
                row.vendor.VndrName.TrimEnd(),
                row.assignment.EmployeeId,
                row.employee.LastName.TrimEnd(),
                row.employee.FirstName.TrimEnd()))
            .ToListAsync(ct);
    }

    public Task InsertEmployeeAsync(int vndrId, int empId, int userId, CancellationToken ct = default) =>
        Translate(() => InsertAsync(
            new VendorEmployee { VendorId = vndrId, EmployeeId = empId, LastUpdateUserId = userId, LastUpdateDateTime = DateTime.Now },
            ct));

    public Task DeleteEmployeeAsync(int vndrId, int empId, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var deleted = await VendorEmployees
                .Where(a => a.VendorId == vndrId && a.EmployeeId == empId && a.RowVersion == rowVersion)
                .ExecuteDeleteAsync(ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException("The vendor employee was changed or removed since it was read.");
        });

    // ---- Vendor contacts ----

    public async Task<IReadOnlyList<VendorContactSummary>> GetContactsAsync(int vndrId, CancellationToken ct = default) =>
        await (from link in context.Set<VendorContact>()
               join contact in Contacts on link.ContactId equals contact.ContactId
               join type in context.Set<ContactType>() on contact.ContactTypeCode equals type.ContactTypeCd into types
               from type in types.DefaultIfEmpty()
               where link.VendorId == vndrId && contact.ContactTypeCode != "V-R"
               orderby contact.ContactLastName, contact.ContactFirstName, contact.ContactId
               select new VendorContactSummary(
                   contact.ContactId,
                   (contact.ContactFirstName == null && contact.ContactLastName == null ? contact.ContactName : contact.ContactFirstName)!.TrimEnd(),
                   contact.ContactLastName!.TrimEnd(),
                   contact.TitleDescription!.TrimEnd(),
                   contact.VendorUserId!.TrimEnd(),
                   contact.ContactTypeCode.TrimEnd(),
                   type!.ContactTypeDesc.TrimEnd(),
                   contact.ContactEmailAddress,
                   contact.ContactEmailAddressExternal,
                   Phones
                       .Where(p => p.ContactId == contact.ContactId && p.ContactPhoneTypeIndicator == "P")
                       .OrderBy(p => p.ContactPhoneNumberId)
                       .Select(p => p.ContactPhoneNumber.TrimEnd())
                       .FirstOrDefault(),
                   contact.ActiveIndicator ?? "Y"))
            .ToListAsync(ct);

    public async Task<VendorContactDto?> FindContactAsync(int vndrId, int contactId, CancellationToken ct = default)
    {
        var contact = await (
                from link in context.Set<VendorContact>()
                join row in Contacts on link.ContactId equals row.ContactId
                where link.VendorId == vndrId && link.ContactId == contactId && row.ContactTypeCode != "V-R"
                select new VendorContactDto
                {
                    ContactId = row.ContactId,
                    VndrId = link.VendorId,
                    ContactFirstName = (row.ContactFirstName == null && row.ContactLastName == null ? row.ContactName : row.ContactFirstName)!.TrimEnd(),
                    ContactLastName = row.ContactLastName!.TrimEnd(),
                    ContactTypeCd = row.ContactTypeCode.TrimEnd(),
                    TitleDesc = row.TitleDescription!.TrimEnd(),
                    VndrUserId = row.VendorUserId!.TrimEnd(),
                    ContactEmailAddr = row.ContactEmailAddress,
                    ContactEmailAddrExternal = row.ContactEmailAddressExternal,
                    ContactAddr1 = row.ContactAddress1,
                    ContactAddr2 = row.ContactAddress2,
                    ContactCity = row.ContactCity,
                    ContactState = row.ContactState!.TrimEnd(),
                    ContactZip = row.ContactZip!.TrimEnd(),
                    ContactCountry = row.ContactCountry.TrimEnd(),
                    ActiveInd = row.ActiveIndicator ?? "Y",
                    LastUpdateUserId = row.LastUpdateUserId,
                    LastUpdateDt = row.LastUpdateDateTime,
                    LastUpdateUserName = Employees
                        .Where(u => u.EmployeeId == row.LastUpdateUserId)
                        .Select(u => u.EmployeeId.ToString() + " - " + u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd())
                        .FirstOrDefault(),
                    RowVersion = row.RowVersion,
                })
            .FirstOrDefaultAsync(ct);
        if (contact is null)
        {
            return null;
        }

        contact.Phones = await Phones
            .Where(p => p.ContactId == contactId)
            .OrderBy(p => p.ContactPhoneNumberId)
            .Select(p => new VendorContactPhoneDto
            {
                ContactPhoneNumId = p.ContactPhoneNumberId,
                ContactPhoneTypeInd = p.ContactPhoneTypeIndicator.TrimEnd(),
                ContactPhoneNum = p.ContactPhoneNumber.TrimEnd(),
                ContactPhoneExt = p.ContactPhoneExtension!.TrimEnd(),
                RowVersion = p.RowVersion,
            })
            .ToListAsync(ct);
        return contact;
    }

    public async Task<IReadOnlyList<ContactTypeOption>> GetContactTypesAsync(CancellationToken ct = default) =>
        await context.Set<ContactType>()
            .Where(t => t.ActiveInd == "Y" && !OrderContactTypes.Contains(t.ContactTypeCd))
            .OrderBy(t => t.ContactTypeDesc)
            .Select(t => new ContactTypeOption(t.ContactTypeCd.TrimEnd(), t.ContactTypeDesc.TrimEnd()))
            .ToListAsync(ct);

    /// <summary>
    /// The contact, then its vendor link, as two statements like before: a rejected link leaves the contact row in
    /// place (the caller's transaction decides).
    /// </summary>
    public Task<int> InsertContactAsync(int vndrId, VendorContactValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var contact = new Contact
            {
                ContactFirstName = Truncate(values.FirstName, 30),
                ContactLastName = Truncate(values.LastName, 30),
                VendorUserId = Truncate(values.VndrUserId, 20),
                ContactCountry = Truncate(values.Country, 3)!,
                ContactAddress1 = Truncate(values.Addr1, 100),
                ContactTypeCode = Truncate(values.ContactTypeCd, 3)!,
                ContactAddress2 = Truncate(values.Addr2, 100),
                ContactCity = Truncate(values.City, 35),
                ContactState = Truncate(values.State, 3),
                ContactZip = Truncate(values.Zip, 9),
                ContactEmailAddress = Truncate(values.EmailAddr, 50),
                TitleDescription = Truncate(values.TitleDesc, 50),
                LastUpdateUserId = userId,
                LastUpdateDateTime = DateTime.Now,
                ActiveIndicator = Truncate(values.ActiveInd, 1),
                ContactEmailAddressExternal = Truncate(values.EmailAddrExternal, 50),
            };
            await InsertAsync(contact, ct);
            await InsertAsync(
                new VendorContact { VendorId = vndrId, ContactId = contact.ContactId, LastUpdateUserId = userId, LastUpdateDateTime = DateTime.Now },
                ct);
            return contact.ContactId;
        });

    public Task UpdateContactAsync(int contactId, VendorContactValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var firstName = Truncate(values.FirstName, 30);
            var lastName = Truncate(values.LastName, 30);
            var vendorUserId = Truncate(values.VndrUserId, 20);
            var country = Truncate(values.Country, 3)!;
            var address1 = Truncate(values.Addr1, 100);
            var typeCode = Truncate(values.ContactTypeCd, 3)!;
            var address2 = Truncate(values.Addr2, 100);
            var city = Truncate(values.City, 35);
            var state = Truncate(values.State, 3);
            var zip = Truncate(values.Zip, 9);
            var email = Truncate(values.EmailAddr, 50);
            var title = Truncate(values.TitleDesc, 50);
            var active = Truncate(values.ActiveInd, 1);
            var external = Truncate(values.EmailAddrExternal, 50);
            var updated = await Contacts
                .Where(c => c.ContactId == contactId && c.RowVersion == rowVersion)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(c => c.ContactFirstName, firstName)
                        .SetProperty(c => c.ContactLastName, lastName)
                        .SetProperty(c => c.VendorUserId, vendorUserId)
                        .SetProperty(c => c.ContactCountry, country)
                        .SetProperty(c => c.ContactAddress1, address1)
                        .SetProperty(c => c.ContactTypeCode, typeCode)
                        .SetProperty(c => c.ContactAddress2, address2)
                        .SetProperty(c => c.ContactCity, city)
                        .SetProperty(c => c.ContactState, state)
                        .SetProperty(c => c.ContactZip, zip)
                        .SetProperty(c => c.ContactEmailAddress, email)
                        .SetProperty(c => c.TitleDescription, title)
                        .SetProperty(c => c.LastUpdateUserId, userId)
                        .SetProperty(c => c.LastUpdateDateTime, c => DateTime.Now)
                        .SetProperty(c => c.ActiveIndicator, active)
                        .SetProperty(c => c.ContactEmailAddressExternal, external),
                    ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The contact was changed or deleted since it was read.");
        });

    /// <summary>Nothing is deleted while purchase orders use the contact; otherwise the link, the phones and the contact go, in that order.</summary>
    public Task<bool> DeleteContactAsync(int vndrId, int contactId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            if (await context.Set<PurchaseOrder>().AnyAsync(o => o.ContactId == contactId, ct))
            {
                return false;
            }

            await context.Set<VendorContact>().Where(l => l.VendorId == vndrId && l.ContactId == contactId).ExecuteDeleteAsync(ct);
            await Phones.Where(p => p.ContactId == contactId).ExecuteDeleteAsync(ct);
            await Contacts.Where(c => c.ContactId == contactId).ExecuteDeleteAsync(ct);
            return true;
        });

    public Task SavePhonesAsync(int contactId, IReadOnlyList<VendorContactPhoneValues> phones, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var keep = phones.Where(p => p.ContactPhoneNumId > 0).Select(p => p.ContactPhoneNumId).ToArray();
            await Phones.Where(p => p.ContactId == contactId && !keep.Contains(p.ContactPhoneNumberId)).ExecuteDeleteAsync(ct);

            foreach (var phone in phones)
            {
                var type = Truncate(phone.TypeInd, 3)!;
                var number = Truncate(phone.Number, 20)!;
                var extension = Truncate(phone.Extension, 10);
                if (phone.ContactPhoneNumId > 0)
                {
                    var phoneId = phone.ContactPhoneNumId;
                    var rowVersion = phone.RowVersion;
                    var updated = await Phones
                        .Where(p => p.ContactPhoneNumberId == phoneId && p.ContactId == contactId && p.RowVersion == rowVersion)
                        .ExecuteUpdateAsync(
                            s => s.SetProperty(p => p.ContactPhoneNumber, number)
                                .SetProperty(p => p.ContactPhoneTypeIndicator, type)
                                .SetProperty(p => p.ContactPhoneExtension, extension)
                                .SetProperty(p => p.LastUpdateUserId, userId)
                                .SetProperty(p => p.LastUpdateDateTime, p => DateTime.Now),
                            ct);
                    if (updated == 0)
                    {
                        throw new ConcurrencyConflictException("A phone number of the contact was changed or deleted since it was read.");
                    }
                }
                else
                {
                    await InsertAsync(
                        new ContactPhone
                        {
                            ContactId = contactId,
                            ContactPhoneNumber = number,
                            ContactPhoneTypeIndicator = type,
                            ContactPhoneExtension = extension,
                            LastUpdateUserId = userId,
                            LastUpdateDateTime = DateTime.Now,
                        },
                        ct);
                }
            }

            return phones.Count;
        });

    /// <summary>The legacy STR_VNDR_ALLEMP filter: an active consultant of type TECH or TS.</summary>
    private Expression<Func<Employee, bool>> EligibleEmployee()
    {
        var types = EmployeeTypes;
        return e => e.ActiveInd == "Y" && e.ConsultantIndicator == "Y"
            && types.Any(t => t.EmployeeId == e.EmployeeId && TechnicianTypes.Contains(t.EmployeeTypeCode));
    }

    /// <summary>Inserts one row and stops tracking it, also when the insert fails, so the request's context stays clean.</summary>
    private async Task<int> InsertAsync<TEntity>(TEntity entity, CancellationToken ct)
        where TEntity : class
    {
        context.Add(entity);
        try
        {
            return await context.SaveChangesAsync(ct);
        }
        finally
        {
            context.Entry(entity).State = EntityState.Detached;
        }
    }

    private static IReadOnlyDictionary<string, string> ToDictionary(IReadOnlyList<VendorCodeOption> rows) =>
        rows.GroupBy(r => r.Code, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().Description, StringComparer.OrdinalIgnoreCase);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);

    /// <summary>The value cut to the column length, as the earlier fixed-size parameters sent it.</summary>
    private static string? Truncate(string? value, int length) => value is { Length: var size } && size > length ? value[..length] : value;

    /// <summary>SQL errors as the application's exceptions (duplicate key, foreign key, legacy concurrency error 50010).</summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception ex) when (SqlError(ex) is { } sql && Is(sql, 2601, 2627))
        {
            throw new DuplicateKeyException("A row with the same key already exists.", sql);
        }
        catch (Exception ex) when (SqlError(ex) is { } sql && Is(sql, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", sql);
        }
        catch (Exception ex) when (SqlError(ex) is { } sql && sql.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The row was changed since it was read.", sql);
        }
    }

    /// <summary>The SqlException itself (raw commands) or the one inside a DbUpdateException (SaveChanges).</summary>
    private static SqlException? SqlError(Exception exception) =>
        exception as SqlException ?? (exception as DbUpdateException)?.InnerException as SqlException;

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));
}
