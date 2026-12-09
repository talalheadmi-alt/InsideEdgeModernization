using System.Data;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL of the Vendor screen and its Vendor Employee and Vendor Contact popups over the legacy vendor,
/// vndr_type, terms_of_billing, vndr_emp, employee, emp_emp_type, contact, vndr_contact, contact_phone_num and country
/// tables (shared with the running WinForms application; no schema change). The writes are the statements of
/// usp_vendor_i_u_vndr_emp, usp_vendor_i_u_vendor_contacts and usp_contact_phone_num, matching curr_timestamp where
/// the legacy procedure does.
/// </summary>
public sealed class VendorQueries(IDapperContext dapper) : IVendorQueries, IVendorStore
{
    /// <summary>The order contact types (O-*): the legacy ContactScreen shows them on the order screen only.</summary>
    private static readonly string[] OrderContactTypes = ["O-P", "O-T", "O-R"];

    private const string EligibleEmployee =
        "e.[active_ind] = 'Y' AND e.[consultant_ind] = 'Y' " +
        "AND EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id] AND t.[emp_type_cd] IN ('TECH', 'TS'))";

    private const string UserName =
        "(SELECT CONVERT(varchar(11), u.[emp_id]) + ' - ' + RTRIM(u.[emp_last_name]) + ', ' + RTRIM(u.[emp_first_name]) FROM [dbo].[employee] u WHERE u.[emp_id] = {0}.[last_update_userid])";

    // ---- Vendor form ----

    public async Task<CountryMaskFacts?> FindCountryAsync(string country, CancellationToken ct = default) =>
        (await dapper.QueryAsync<CountryMaskFacts>(
            "SELECT RTRIM([country]) AS CountryCode, NULLIF(RTRIM([zip_mask]), '') AS ZipMask, NULLIF(RTRIM([phone_mask]), '') AS PhoneMask, " +
            "NULLIF(RTRIM([us_territory_ind]), '') AS UsTerritoryInd, CAST(CASE WHEN [active_ind] = 'Y' THEN 1 ELSE 0 END AS bit) AS IsActive " +
            "FROM [dbo].[country] WHERE [country] = @country;",
            new { country = Ansi(country, 3) },
            ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<VendorCodeOption>> GetVendorTypesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<VendorCodeOption>(
            "SELECT RTRIM([vndr_type_cd]) AS Code, RTRIM([vndr_type_desc]) AS Description FROM [dbo].[vndr_type] WHERE [active_ind] = 'Y' ORDER BY [vndr_type_desc];",
            ct: ct);

    public Task<IReadOnlyList<VendorCodeOption>> GetTermsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<VendorCodeOption>(
            "SELECT RTRIM([terms_cd]) AS Code, RTRIM([terms_cd_desc]) AS Description FROM [dbo].[terms_of_billing] WHERE [active_ind] = 'Y' ORDER BY [terms_cd];",
            ct: ct);

    public async Task<IReadOnlyDictionary<string, string>> GetVendorTypeNamesAsync(CancellationToken ct = default) =>
        ToDictionary(await dapper.QueryAsync<VendorCodeOption>(
            "SELECT RTRIM([vndr_type_cd]) AS Code, RTRIM([vndr_type_desc]) AS Description FROM [dbo].[vndr_type];", ct: ct));

    public async Task<IReadOnlyDictionary<string, string>> GetTermsNamesAsync(CancellationToken ct = default) =>
        ToDictionary(await dapper.QueryAsync<VendorCodeOption>(
            "SELECT RTRIM([terms_cd]) AS Code, RTRIM([terms_cd_desc]) AS Description FROM [dbo].[terms_of_billing];", ct: ct));

    public Task<string?> FindVendorTypeAsync(int vndrId, CancellationToken ct = default) =>
        dapper.QuerySingleOrDefaultAsync<string?>(
            "SELECT RTRIM([vndr_type_cd]) FROM [dbo].[vendor] WHERE [vndr_id] = @vndrId;", new { vndrId }, ct: ct);

    public async Task<int> CountEmployeesAsync(int vndrId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM [dbo].[vndr_emp] WHERE [vndr_id] = @vndrId;", new { vndrId }, ct: ct);

    // ---- Vendor employees ----

    public Task<IReadOnlyList<VendorEmployeeDto>> GetEmployeesAsync(int vndrId, CancellationToken ct = default) =>
        dapper.QueryAsync<VendorEmployeeDto>(
            "SELECT ve.[vndr_id] AS VndrId, ve.[emp_id] AS EmpId, RTRIM(e.[emp_last_name]) AS EmpLastName, RTRIM(e.[emp_first_name]) AS EmpFirstName, " +
            "(SELECT TOP (1) RTRIM(t.[emp_type_cd]) FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = ve.[emp_id] " +
            "ORDER BY CASE WHEN t.[emp_type_cd] IN ('TECH', 'TS') THEN 0 ELSE 1 END, t.[emp_type_cd]) AS EmpTypeCd, " +
            "ve.[last_update_userid] AS LastUpdateUserId, ve.[last_update_dt] AS LastUpdateDt, " + string.Format(UserName, "ve") + " AS LastUpdateUserName, " +
            "ve.[curr_timestamp] AS RowVersion " +
            "FROM [dbo].[vndr_emp] ve LEFT JOIN [dbo].[employee] e ON e.[emp_id] = ve.[emp_id] WHERE ve.[vndr_id] = @vndrId ORDER BY ve.[emp_id];",
            new { vndrId },
            ct: ct);

    public Task<IReadOnlyList<VendorEmployeeCandidate>> GetEmployeeCandidatesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<VendorEmployeeCandidate>(
            "SELECT e.[emp_id] AS EmpId, RTRIM(e.[emp_last_name]) AS EmpLastName, RTRIM(e.[emp_first_name]) AS EmpFirstName, " +
            "(SELECT TOP (1) RTRIM(t.[emp_type_cd]) FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id] AND t.[emp_type_cd] IN ('TECH', 'TS') ORDER BY t.[emp_type_cd]) AS EmpTypeCd, " +
            "(SELECT TOP (1) ve.[vndr_id] FROM [dbo].[vndr_emp] ve WHERE ve.[emp_id] = e.[emp_id] ORDER BY ve.[vndr_id]) AS VndrId " +
            "FROM [dbo].[employee] e WHERE " + EligibleEmployee + " ORDER BY e.[emp_id];",
            ct: ct);

    public async Task<bool> IsEligibleEmployeeAsync(int empId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[employee] e WHERE e.[emp_id] = @empId AND " + EligibleEmployee + ";", new { empId }, ct: ct) > 0;

    public Task<int?> FindVendorOfEmployeeAsync(int empId, CancellationToken ct = default) =>
        dapper.QuerySingleOrDefaultAsync<int?>(
            "SELECT TOP (1) [vndr_id] FROM [dbo].[vndr_emp] WHERE [emp_id] = @empId ORDER BY [vndr_id];", new { empId }, ct: ct);

    public Task<IReadOnlyList<VendorEmployeeMatch>> FindVendorsByEmployeeAsync(int? empId, string? lastNamePrefix, CancellationToken ct = default) =>
        dapper.QueryAsync<VendorEmployeeMatch>(
            "SELECT TOP (200) v.[vndr_id] AS VndrId, RTRIM(v.[vndr_name]) AS VndrName, ve.[emp_id] AS EmpId, " +
            "RTRIM(e.[emp_last_name]) AS EmpLastName, RTRIM(e.[emp_first_name]) AS EmpFirstName " +
            "FROM [dbo].[vndr_emp] ve INNER JOIN [dbo].[vendor] v ON v.[vndr_id] = ve.[vndr_id] INNER JOIN [dbo].[employee] e ON e.[emp_id] = ve.[emp_id] " +
            "WHERE (@empId IS NULL OR ve.[emp_id] = @empId) AND (@lastName IS NULL OR e.[emp_last_name] LIKE @lastName ESCAPE '\\') " +
            "ORDER BY e.[emp_last_name], e.[emp_first_name], v.[vndr_name];",
            new { empId, lastName = lastNamePrefix is null ? null : Ansi(EscapeLike(lastNamePrefix) + "%", 40) },
            ct: ct);

    public Task InsertEmployeeAsync(int vndrId, int empId, int userId, CancellationToken ct = default) =>
        Translate(() => dapper.ExecuteAsync(
            "INSERT INTO [dbo].[vndr_emp] ([vndr_id], [emp_id], [last_update_userid], [last_update_dt]) VALUES (@vndrId, @empId, @userId, GETDATE());",
            new { vndrId, empId, userId },
            ct: ct));

    public Task DeleteEmployeeAsync(int vndrId, int empId, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = new DynamicParameters(new { vndrId, empId });
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var deleted = await dapper.ExecuteAsync(
                "DELETE FROM [dbo].[vndr_emp] WHERE [vndr_id] = @vndrId AND [emp_id] = @empId AND [curr_timestamp] = @rowVersion;", parameters, ct: ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException("The vendor employee was changed or removed since it was read.");
        });

    // ---- Vendor contacts ----

    public Task<IReadOnlyList<VendorContactSummary>> GetContactsAsync(int vndrId, CancellationToken ct = default) =>
        dapper.QueryAsync<VendorContactSummary>(
            "SELECT c.[contact_id] AS ContactId, " +
            "RTRIM(CASE WHEN c.[contact_first_name] IS NULL AND c.[contact_last_name] IS NULL THEN c.[contact_name] ELSE c.[contact_first_name] END) AS ContactFirstName, " +
            "RTRIM(c.[contact_last_name]) AS ContactLastName, RTRIM(c.[title_desc]) AS TitleDesc, RTRIM(c.[vndr_user_id]) AS VndrUserId, " +
            "RTRIM(c.[contact_type_cd]) AS ContactTypeCd, RTRIM(t.[contact_type_desc]) AS ContactTypeDesc, " +
            "c.[contact_email_addr] AS ContactEmailAddr, c.[contact_email_addr_external] AS ContactEmailAddrExternal, " +
            "(SELECT TOP (1) RTRIM(p.[contact_phone_num]) FROM [dbo].[contact_phone_num] p WHERE p.[contact_id] = c.[contact_id] AND p.[contact_phone_type_ind] = 'P' ORDER BY p.[contact_phone_num_id]) AS PrimaryPhone, " +
            "ISNULL(c.[active_ind], 'Y') AS ActiveInd " +
            "FROM [dbo].[vndr_contact] vc INNER JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
            "LEFT JOIN [dbo].[contact_type] t ON t.[contact_type_cd] = c.[contact_type_cd] " +
            "WHERE vc.[vndr_id] = @vndrId AND c.[contact_type_cd] <> 'V-R' ORDER BY c.[contact_last_name], c.[contact_first_name], c.[contact_id];",
            new { vndrId },
            ct: ct);

    public async Task<VendorContactDto?> FindContactAsync(int vndrId, int contactId, CancellationToken ct = default)
    {
        var contact = (await dapper.QueryAsync<VendorContactDto>(
            "SELECT c.[contact_id] AS ContactId, vc.[vndr_id] AS VndrId, " +
            "RTRIM(CASE WHEN c.[contact_first_name] IS NULL AND c.[contact_last_name] IS NULL THEN c.[contact_name] ELSE c.[contact_first_name] END) AS ContactFirstName, " +
            "RTRIM(c.[contact_last_name]) AS ContactLastName, RTRIM(c.[contact_type_cd]) AS ContactTypeCd, RTRIM(c.[title_desc]) AS TitleDesc, " +
            "RTRIM(c.[vndr_user_id]) AS VndrUserId, c.[contact_email_addr] AS ContactEmailAddr, c.[contact_email_addr_external] AS ContactEmailAddrExternal, " +
            "c.[contact_addr_1] AS ContactAddr1, c.[contact_addr_2] AS ContactAddr2, c.[contact_city] AS ContactCity, RTRIM(c.[contact_state]) AS ContactState, " +
            "RTRIM(c.[contact_zip]) AS ContactZip, RTRIM(c.[contact_country]) AS ContactCountry, ISNULL(c.[active_ind], 'Y') AS ActiveInd, " +
            "c.[last_update_userid] AS LastUpdateUserId, c.[last_update_dt] AS LastUpdateDt, " + string.Format(UserName, "c") + " AS LastUpdateUserName, " +
            "c.[curr_timestamp] AS RowVersion " +
            "FROM [dbo].[vndr_contact] vc INNER JOIN [dbo].[contact] c ON c.[contact_id] = vc.[contact_id] " +
            "WHERE vc.[vndr_id] = @vndrId AND vc.[contact_id] = @contactId AND c.[contact_type_cd] <> 'V-R';",
            new { vndrId, contactId },
            ct: ct)).FirstOrDefault();
        if (contact is null)
        {
            return null;
        }

        contact.Phones = await dapper.QueryAsync<VendorContactPhoneDto>(
            "SELECT [contact_phone_num_id] AS ContactPhoneNumId, RTRIM([contact_phone_type_ind]) AS ContactPhoneTypeInd, RTRIM([contact_phone_num]) AS ContactPhoneNum, " +
            "RTRIM([contact_phone_ext]) AS ContactPhoneExt, [curr_timestamp] AS RowVersion " +
            "FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId ORDER BY [contact_phone_num_id];",
            new { contactId },
            ct: ct);
        return contact;
    }

    public Task<IReadOnlyList<ContactTypeOption>> GetContactTypesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<ContactTypeOption>(
            "SELECT RTRIM([contact_type_cd]) AS Code, RTRIM([contact_type_desc]) AS Description FROM [dbo].[contact_type] " +
            "WHERE [active_ind] = 'Y' AND [contact_type_cd] NOT IN @orderTypes ORDER BY [contact_type_desc];",
            new { orderTypes = OrderContactTypes },
            ct: ct);

    public Task<int> InsertContactAsync(int vndrId, VendorContactValues values, int userId, CancellationToken ct = default) =>
        Translate(async () => (await dapper.QueryAsync<int>(
            "DECLARE @contact_id int; " +
            "INSERT INTO [dbo].[contact] ([contact_first_name], [contact_last_name], [vndr_user_id], [contact_country], [contact_addr_1], [contact_type_cd], " +
            "[contact_addr_2], [contact_city], [contact_state], [contact_zip], [contact_email_addr], [title_desc], [last_update_userid], [last_update_dt], " +
            "[active_ind], [contact_email_addr_external]) " +
            "VALUES (@firstName, @lastName, @vendorUserId, @country, @addr1, @typeCd, @addr2, @city, @state, @zip, @email, @title, @userId, GETDATE(), @active, @external); " +
            "SET @contact_id = CAST(SCOPE_IDENTITY() AS int); " +
            "INSERT INTO [dbo].[vndr_contact] ([vndr_id], [contact_id], [last_update_userid], [last_update_dt]) VALUES (@vndrId, @contact_id, @userId, GETDATE()); " +
            "SELECT @contact_id;",
            ContactParameters(values, userId, vndrId),
            ct: ct)).Single());

    public Task UpdateContactAsync(int contactId, VendorContactValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = ContactParameters(values, userId, null);
            parameters.Add("contactId", contactId);
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var updated = await dapper.ExecuteAsync(
                "UPDATE [dbo].[contact] SET [contact_first_name] = @firstName, [contact_last_name] = @lastName, [vndr_user_id] = @vendorUserId, " +
                "[contact_country] = @country, [contact_addr_1] = @addr1, [contact_type_cd] = @typeCd, [contact_addr_2] = @addr2, [contact_city] = @city, " +
                "[contact_state] = @state, [contact_zip] = @zip, [contact_email_addr] = @email, [title_desc] = @title, [last_update_userid] = @userId, " +
                "[last_update_dt] = GETDATE(), [active_ind] = @active, [contact_email_addr_external] = @external " +
                "WHERE [contact_id] = @contactId AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The contact was changed or deleted since it was read.");
        });

    public Task<bool> DeleteContactAsync(int vndrId, int contactId, CancellationToken ct = default) =>
        Translate(async () => await dapper.ExecuteScalarAsync<int>(
            "IF EXISTS (SELECT 1 FROM [dbo].[purchase_order] WHERE [contact_id] = @contactId) SELECT 0; " +
            "ELSE BEGIN " +
            "DELETE FROM [dbo].[vndr_contact] WHERE [vndr_id] = @vndrId AND [contact_id] = @contactId; " +
            "DELETE FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId; " +
            "DELETE FROM [dbo].[contact] WHERE [contact_id] = @contactId; " +
            "SELECT 1; END",
            new { vndrId, contactId },
            ct: ct) == 1);

    public Task SavePhonesAsync(int contactId, IReadOnlyList<VendorContactPhoneValues> phones, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var keep = phones.Where(p => p.ContactPhoneNumId > 0).Select(p => p.ContactPhoneNumId).ToArray();
            await dapper.ExecuteAsync(
                keep.Length == 0
                    ? "DELETE FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId;"
                    : "DELETE FROM [dbo].[contact_phone_num] WHERE [contact_id] = @contactId AND [contact_phone_num_id] NOT IN @keep;",
                new { contactId, keep },
                ct: ct);

            foreach (var phone in phones)
            {
                var parameters = new DynamicParameters();
                parameters.Add("contactId", contactId);
                parameters.Add("type", Ansi(phone.TypeInd, 3));
                parameters.Add("number", Ansi(phone.Number, 20));
                parameters.Add("extension", Ansi(phone.Extension, 10));
                parameters.Add("userId", userId);
                if (phone.ContactPhoneNumId > 0)
                {
                    parameters.Add("id", phone.ContactPhoneNumId);
                    parameters.Add("rowVersion", phone.RowVersion, DbType.Binary, size: 8);
                    var updated = await dapper.ExecuteAsync(
                        "UPDATE [dbo].[contact_phone_num] SET [contact_phone_num] = @number, [contact_phone_type_ind] = @type, [contact_phone_ext] = @extension, " +
                        "[last_update_userid] = @userId, [last_update_dt] = GETDATE() " +
                        "WHERE [contact_phone_num_id] = @id AND [contact_id] = @contactId AND [curr_timestamp] = @rowVersion;",
                        parameters,
                        ct: ct);
                    if (updated == 0)
                    {
                        throw new ConcurrencyConflictException("A phone number of the contact was changed or deleted since it was read.");
                    }
                }
                else
                {
                    await dapper.ExecuteAsync(
                        "INSERT INTO [dbo].[contact_phone_num] ([contact_id], [contact_phone_num], [contact_phone_type_ind], [contact_phone_ext], [last_update_userid], [last_update_dt]) " +
                        "VALUES (@contactId, @number, @type, @extension, @userId, GETDATE());",
                        parameters,
                        ct: ct);
                }
            }

            return phones.Count;
        });

    private static DynamicParameters ContactParameters(VendorContactValues values, int userId, int? vndrId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("firstName", Ansi(values.FirstName, 30));
        parameters.Add("lastName", Ansi(values.LastName, 30));
        parameters.Add("vendorUserId", Ansi(values.VndrUserId, 20));
        parameters.Add("country", Ansi(values.Country, 3));
        parameters.Add("addr1", Ansi(values.Addr1, 100));
        parameters.Add("typeCd", Ansi(values.ContactTypeCd, 3));
        parameters.Add("addr2", Ansi(values.Addr2, 100));
        parameters.Add("city", Ansi(values.City, 35));
        parameters.Add("state", Ansi(values.State, 3));
        parameters.Add("zip", Ansi(values.Zip, 9));
        parameters.Add("email", Ansi(values.EmailAddr, 50));
        parameters.Add("title", Ansi(values.TitleDesc, 50));
        parameters.Add("active", Ansi(values.ActiveInd, 1));
        parameters.Add("external", Ansi(values.EmailAddrExternal, 50));
        parameters.Add("userId", userId);
        if (vndrId is { } id)
        {
            parameters.Add("vndrId", id);
        }

        return parameters;
    }

    private static IReadOnlyDictionary<string, string> ToDictionary(IReadOnlyList<VendorCodeOption> rows) =>
        rows.GroupBy(r => r.Code, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().Description, StringComparer.OrdinalIgnoreCase);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    /// <summary>SQL errors as the application's exceptions (duplicate key, foreign key, legacy concurrency error 50010).</summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (Is(ex, 2601, 2627))
        {
            throw new DuplicateKeyException("A row with the same key already exists.", ex);
        }
        catch (SqlException ex) when (Is(ex, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", ex);
        }
        catch (SqlException ex) when (ex.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The row was changed since it was read.", ex);
        }
    }

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));
}
