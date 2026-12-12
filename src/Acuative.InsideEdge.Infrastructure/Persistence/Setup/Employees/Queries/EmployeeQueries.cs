using System.Data;
using System.Globalization;
using System.Linq.Expressions;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Domain.Setup.Administration;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Inventory;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

/// <summary>
/// Queries of the Employees screen over the legacy employee tables (shared with the running WinForms application; no
/// schema change), as LINQ on the tables EF maps. The search is legacy Employee_Search.sql, the form STR_EMP_DETAIL_SQL
/// without the password and SSN columns, the history Employee_GetHistory.sql. The save calls usp_employee_i_u_employee_profile
/// like the legacy screen, so the employee, emp_emp_type, warehouse and emp_chg rows are those of WinForms; the credit card
/// writes are the statements of usp_employee_i_u_emp_credit with curr_timestamp checks.
/// </summary>
public sealed class EmployeeQueries(IDapperContext dapper, AppDbContext context) : IEmployeeQueries, IEmployeeStore
{
    private const string SaveProcedure = "dbo.usp_employee_i_u_employee_profile";

    private const string ConflictMessage = "The credit card was changed or deleted since it was read.";

    // ---- Search and form ----

    public async Task<PagedResult<EmployeeListItemDto>> SearchAsync(
        EmployeeListFilter filter, string? sortBy, bool descending, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var employees = Filter(
            context.Set<Employee>(), filter.EmployeeId, Prefix(filter.LastName), Prefix(filter.FirstName), Prefix(filter.LanId), filter.ActiveOnly);

        var rows =
            from e in employees
            // The employee type of the employee (emp_emp_type allows several; the legacy screen shows the first).
            from type in context.Set<EmployeeEmployeeType>().Where(x => x.EmployeeId == e.EmployeeId).OrderBy(x => x.EmployeeTypeCode).Take(1).DefaultIfEmpty()
            let typeCode = type!.EmployeeTypeCode
            from employeeType in context.Set<EmpType>().Where(t => t.EmpTypeCd == typeCode).DefaultIfEmpty()
            from employmentType in context.Set<EmployeeEmploymentType>().Where(t => t.EmployeeEmploymentTypeCode == e.EmployeeEmploymentTypeCode).DefaultIfEmpty()
            from department in context.Set<Department>().Where(d => d.DeptId == e.DepartmentId).DefaultIfEmpty()
            from title in context.Set<EmpTitle>().Where(t => t.EmpTitleCd == e.TitleCode).DefaultIfEmpty()
            from office in context.Set<Office>().Where(o => o.OfficeCd == e.OfficeCode).DefaultIfEmpty()
            from manager in context.Set<Employee>().Where(r => r.EmployeeId == e.ReportsTo).DefaultIfEmpty()
            select new SearchRow
            {
                Employee = e,
                TypeCode = typeCode,
                EmployeeType = employeeType,
                EmploymentType = employmentType,
                Department = department,
                Title = title,
                Office = office,
                Manager = manager,
            };

        var total = await employees.CountAsync(ct);
        var items = await Order(rows, sortBy, descending)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new EmployeeListItemDto
            {
                EmployeeId = r.Employee.EmployeeId,
                LastName = r.Employee.LastName.TrimEnd(),
                FirstName = r.Employee.FirstName.TrimEnd(),
                EmployeeTypeCode = r.TypeCode!.TrimEnd(),
                EmployeeTypeDescription = r.EmployeeType!.EmpTypeDesc.TrimEnd(),
                EmploymentTypeDescription = r.EmploymentType!.EmployeeEmploymentTypeDescription.Replace("\r", "").Replace("\n", "").TrimEnd(),
                DepartmentDescription = r.Department!.DeptDesc.TrimEnd(),
                TitleDescription = r.Title!.EmpTitleDesc.TrimEnd(),
                OfficeDescription = r.Office!.OfficeDesc.TrimEnd(),
                City = r.Employee.City!.TrimEnd(),
                State = r.Employee.State!.TrimEnd(),
                Country = r.Employee.Country!.TrimEnd(),
                LanId = r.Employee.LanId!.TrimEnd(),
                Email = r.Employee.Email!.TrimEnd(),
                ActiveIndicator = r.Employee.ActiveInd,
                ConsultantIndicator = r.Employee.ConsultantIndicator,
                HireDate = r.Employee.HireDate,
                TermDate = r.Employee.TerminationDate,
                ReportsToName = r.Manager == null ? null : r.Manager.LastName.TrimEnd() + ", " + r.Manager.FirstName.TrimEnd(),
                // The warehouse of the employee (not a depot when there are several).
                WarehouseId = context.Set<Warehouse>()
                    .Where(w => w.EmpId == r.Employee.EmployeeId)
                    .OrderBy(w => w.DepotInd == "Y" ? 1 : 0)
                    .ThenBy(w => w.WhseId)
                    .Select(w => (int?)w.WhseId)
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);
        return new PagedResult<EmployeeListItemDto>(items, page, pageSize, total);
    }

    public Task<EmployeeDto?> FindAsync(int employeeId, CancellationToken ct = default) =>
        (from e in context.Set<Employee>().Where(e => e.EmployeeId == employeeId)
         // The employee type of the employee (emp_emp_type allows several; the legacy screen shows the first).
         from type in context.Set<EmployeeEmployeeType>().Where(x => x.EmployeeId == e.EmployeeId).OrderBy(x => x.EmployeeTypeCode).Take(1).DefaultIfEmpty()
         let typeCode = type!.EmployeeTypeCode
         from employeeType in context.Set<EmpType>().Where(t => t.EmpTypeCd == typeCode).DefaultIfEmpty()
         from employmentType in context.Set<EmployeeEmploymentType>().Where(t => t.EmployeeEmploymentTypeCode == e.EmployeeEmploymentTypeCode).DefaultIfEmpty()
         from title in context.Set<EmpTitle>().Where(t => t.EmpTitleCd == e.TitleCode).DefaultIfEmpty()
         from department in context.Set<Department>().Where(d => d.DeptId == e.DepartmentId).DefaultIfEmpty()
         from office in context.Set<Office>().Where(o => o.OfficeCd == e.OfficeCode).DefaultIfEmpty()
         from gpsSource in context.Set<GpsSource>().Where(g => g.GpsSourceCode == e.GpsSourceCode).DefaultIfEmpty()
         from truck in context.Set<TruckView>().Where(t => t.TruckId == e.TruckId).DefaultIfEmpty()
         from manager in context.Set<Employee>().Where(r => r.EmployeeId == e.ReportsTo).DefaultIfEmpty()
         select new EmployeeDto
         {
             EmployeeId = e.EmployeeId,
             LastName = e.LastName.TrimEnd(),
             FirstName = e.FirstName.TrimEnd(),
             EmployeeTypeCode = typeCode!.TrimEnd(),
             EmployeeTypeDescription = employeeType!.EmpTypeDesc.TrimEnd(),
             EmploymentTypeCode = e.EmployeeEmploymentTypeCode!.TrimEnd(),
             EmploymentTypeDescription = employmentType!.EmployeeEmploymentTypeDescription.Replace("\r", "").Replace("\n", "").TrimEnd(),
             TitleCode = e.TitleCode!.TrimEnd(),
             TitleDescription = title!.EmpTitleDesc.TrimEnd(),
             DepartmentId = e.DepartmentId!.TrimEnd(),
             DepartmentDescription = department!.DeptDesc.TrimEnd(),
             ReportsTo = e.ReportsTo,
             ReportsToName = manager == null ? null : manager.LastName.TrimEnd() + ", " + manager.FirstName.TrimEnd(),
             OfficeCode = e.OfficeCode!.TrimEnd(),
             OfficeDescription = office!.OfficeDesc.TrimEnd(),
             Region = (int?)e.Zone,
             DispatchZone = (int?)e.DispatchZone,
             Company = e.Company!.TrimEnd(),
             Address1 = e.Address1!.TrimEnd(),
             Address2 = e.Address2!.TrimEnd(),
             City = e.City!.TrimEnd(),
             State = e.State!.TrimEnd(),
             Zip = e.Zip!.TrimEnd(),
             Country = e.Country!.TrimEnd(),
             Email = e.Email!.TrimEnd(),
             PayrollEmail = e.PayrollEmailAddress!.TrimEnd(),
             LanId = e.LanId!.TrimEnd(),
             PayrollId = e.PayrollIdNumber!.TrimEnd(),
             HireDate = e.HireDate,
             TermDate = e.TerminationDate,
             ActiveIndicator = e.ActiveInd,
             ConsultantIndicator = e.ConsultantIndicator,
             ShipToHoldIndicator = e.ShipToHoldLocationIndicator,
             ArsValidIndicator = e.Employee360ValidIndicator,
             Comments = e.Comments,
             GpsSourceCode = e.GpsSourceCode.TrimEnd(),
             GpsSourceDescription = gpsSource!.SourceDescription.TrimEnd(),
             TruckId = e.TruckId,
             AssignedTruckNumber = (int?)truck!.AssignedTruckNumber,
             TruckActiveIndicator = truck!.ActiveIndicator,
             TruckGpsEnabled = (bool?)truck!.GpsEnabled,
             // The warehouse of the employee (not a depot when there are several).
             WarehouseId = context.Set<Warehouse>()
                 .Where(w => w.EmpId == e.EmployeeId)
                 .OrderBy(w => w.DepotInd == "Y" ? 1 : 0)
                 .ThenBy(w => w.WhseId)
                 .Select(w => (int?)w.WhseId)
                 .FirstOrDefault(),
             LastUpdateUserId = e.LastUpdateUserId,
             LastUpdateDate = e.LastUpdateDateTime,
             LastUpdateUserName = context.Set<Employee>()
                 .Where(u => u.EmployeeId == e.LastUpdateUserId)
                 .Select(u => u.EmployeeId.ToString() + " - " + u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd())
                 .FirstOrDefault(),
             RowVersion = e.RowVersion,
         }).FirstOrDefaultAsync(ct);

    public Task<bool> ExistsAsync(int employeeId, CancellationToken ct = default) =>
        context.Set<Employee>().AnyAsync(e => e.EmployeeId == employeeId, ct);

    public async Task<bool> NameExistsAsync(string lastName, string firstName, CancellationToken ct = default)
    {
        // The legacy varchar(30) parameters cut longer input before the comparison.
        var last = Truncate(lastName, 30);
        var first = Truncate(firstName, 30);
        return last is not null && first is not null
            && await context.Set<Employee>().AnyAsync(e => e.LastName == last && e.FirstName == first, ct);
    }

    public async Task<EmployeeReportsToOption?> FindLanIdConflictAsync(int employeeId, string lanId, CancellationToken ct = default)
    {
        // The legacy varchar(50) parameter cuts longer input; a NULL LAN id matches nothing with "=".
        var lan = Truncate(lanId, 50);
        return lan is null
            ? null
            : await context.Set<Employee>()
                .Where(e => e.EmployeeId != employeeId && e.LanId == lan && e.ActiveInd == "Y")
                .OrderBy(e => e.EmployeeId)
                .Select(e => new EmployeeReportsToOption(e.EmployeeId, e.LastName.TrimEnd() + ", " + e.FirstName.TrimEnd(), null))
                .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<EmployeeHistoryDto>> GetHistoryAsync(int employeeId, CancellationToken ct = default) =>
        await (from c in context.Set<EmployeeChange>().Where(c => c.EmployeeId == employeeId)
               from reason in context.Set<ReasonCode>().Where(r => r.ReasonCd == c.ReasonCode && r.ReasonCdType == c.ReasonCodeType).DefaultIfEmpty()
               from oldType in context.Set<EmpType>().Where(t => t.EmpTypeCd == c.OldEmployeeTypeCode).DefaultIfEmpty()
               from newType in context.Set<EmpType>().Where(t => t.EmpTypeCd == c.NewEmployeeTypeCode).DefaultIfEmpty()
               from oldEmployment in context.Set<EmployeeEmploymentType>().Where(t => t.EmployeeEmploymentTypeCode == c.OldEmployeeEmploymentTypeCode).DefaultIfEmpty()
               from newEmployment in context.Set<EmployeeEmploymentType>().Where(t => t.EmployeeEmploymentTypeCode == c.NewEmployeeEmploymentTypeCode).DefaultIfEmpty()
               from user in context.Set<Employee>().Where(u => u.EmployeeId == c.LastUpdateUserId).DefaultIfEmpty()
               orderby c.LastChangedDateTime, c.LastUpdateDateTime
               select new EmployeeHistoryDto
               {
                   EmployeeId = c.EmployeeId,
                   LastChangedDate = c.LastChangedDateTime,
                   OldEmployeeType = oldType!.EmpTypeDesc.TrimEnd(),
                   NewEmployeeType = newType!.EmpTypeDesc.TrimEnd(),
                   Reason = reason!.ReasonDesc.TrimEnd(),
                   OldHireDate = c.OldHireDate,
                   NewHireDate = c.NewHireDate,
                   OldTermDate = c.OldTerminationDate,
                   NewTermDate = c.NewTerminationDate,
                   OldConsultantIndicator = c.OldConsultantIndicator,
                   NewConsultantIndicator = c.NewConsultantIndicator,
                   LastUpdateUserName = user == null
                       ? c.LastUpdateUserId.ToString()
                       : user.EmployeeId.ToString() + " - " + user.LastName.TrimEnd() + ", " + user.FirstName.TrimEnd(),
                   LastUpdateDate = c.LastUpdateDateTime,
                   Comments = c.Comments!.TrimEnd(),
                   OldEmploymentType = oldEmployment!.EmployeeEmploymentTypeDescription.Replace("\r", "").Replace("\n", "").TrimEnd(),
                   NewEmploymentType = newEmployment!.EmployeeEmploymentTypeDescription.Replace("\r", "").Replace("\n", "").TrimEnd(),
                   OldActiveIndicator = c.OldActiveIndicator,
                   NewActiveIndicator = c.NewActiveIndicator,
               }).ToListAsync(ct);

    // ---- Lookups ----

    public async Task<IReadOnlyList<EmployeeTypeLookup>> GetEmployeeTypesAsync(CancellationToken ct = default) =>
        await context.Set<EmpType>()
            .Where(t => t.ActiveInd == "Y")
            .OrderBy(t => t.EmpTypeCd)
            .Select(t => new EmployeeTypeLookup(t.EmpTypeCd.TrimEnd(), t.EmpTypeDesc.TrimEnd(), t.ZoneReqInd.TrimEnd(), t.DispatchZoneReqInd!.TrimEnd() ?? "N"))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EmploymentTypeLookup>> GetEmploymentTypesAsync(CancellationToken ct = default) =>
        await context.Set<EmployeeEmploymentType>()
            .Where(t => t.ActiveIndicator == "Y")
            .OrderBy(t => t.EmployeeEmploymentTypeDescription)
            .Select(t => new EmploymentTypeLookup(
                t.EmployeeEmploymentTypeCode.TrimEnd(),
                t.EmployeeEmploymentTypeDescription.Replace("\r", "").Replace("\n", "").TrimEnd(),
                t.ConsultantIndicator.TrimEnd(),
                t.EmploymentTypeIndicator!.TrimEnd(),
                t.PayrollEmailIndicator.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EmployeeCodeOption>> GetTitlesAsync(CancellationToken ct = default) =>
        await context.Set<EmpTitle>()
            .Where(t => t.ActiveInd == "Y")
            .OrderBy(t => t.EmpTitleDesc)
            .ThenBy(t => t.EmpTitleCd)
            .Select(t => new EmployeeCodeOption(t.EmpTitleCd.TrimEnd(), t.EmpTitleDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EmployeeCodeOption>> GetDepartmentsAsync(CancellationToken ct = default) =>
        await context.Set<Department>()
            .Where(d => d.ActiveInd == "Y")
            .OrderBy(d => d.DeptDesc)
            .ThenBy(d => d.DeptId)
            .Select(d => new EmployeeCodeOption(d.DeptId.TrimEnd(), d.DeptDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EmployeeCodeOption>> GetOfficesAsync(CancellationToken ct = default) =>
        await context.Set<Office>()
            .Where(o => o.ActiveInd == "Y")
            .OrderBy(o => o.OfficeDesc)
            .Select(o => new EmployeeCodeOption(o.OfficeCd.TrimEnd(), o.OfficeDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EmployeeCodeOption>> GetGpsSourcesAsync(CancellationToken ct = default) =>
        await context.Set<GpsSource>()
            .Where(g => g.ActiveIndicator == "Y")
            .OrderBy(g => g.GuiSequence)
            .Select(g => new EmployeeCodeOption(g.GpsSourceCode.TrimEnd(), g.SourceDescription.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EmployeeReasonOption>> GetReasonCodesAsync(CancellationToken ct = default) =>
        await context.Set<ReasonCode>()
            .Where(r => r.ReasonCdType == "EMP" && r.ActiveInd == "Y")
            .OrderBy(r => r.ReasonCd)
            .Select(r => new EmployeeReasonOption(r.ReasonCd.TrimEnd(), r.ReasonDesc.TrimEnd(), r.CommentsReqInd.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EmployeeReportsToOption>> SearchReportsToAsync(
        int? employeeId, string? lastNamePrefix, string? firstNamePrefix, int take, CancellationToken ct = default) =>
        await (from e in Filter(context.Set<Employee>(), employeeId, Prefix(lastNamePrefix), Prefix(firstNamePrefix), null, activeOnly: true)
               from type in context.Set<EmployeeEmployeeType>().Where(x => x.EmployeeId == e.EmployeeId).OrderBy(x => x.EmployeeTypeCode).Take(1)
               from employeeType in context.Set<EmpType>().Where(t => t.EmpTypeCd == type.EmployeeTypeCode).DefaultIfEmpty()
               orderby e.LastName, e.FirstName, e.EmployeeId
               select new EmployeeReportsToOption(e.EmployeeId, e.LastName.TrimEnd() + ", " + e.FirstName.TrimEnd(), employeeType!.EmpTypeDesc.TrimEnd()))
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(ct);

    // ---- Skill Codes and Credit Cards tabs ----

    public async Task<IReadOnlyList<EmployeeSkillDto>> GetSkillsAsync(int employeeId, CancellationToken ct = default) =>
        await (from s in context.Set<EmployeeSkillAssignment>().Where(s => s.EmployeeId == employeeId)
               join skill in context.Set<EmpSkillSet>() on s.SkillCode equals skill.EmpSkillCd
               orderby s.SkillCode
               select new EmployeeSkillDto
               {
                   SkillCode = s.SkillCode.TrimEnd(),
                   SkillDescription = skill.EmpSkillDesc.TrimEnd(),
                   SkillActiveIndicator = skill.ActiveInd,
                   // emp_skill_proficiency allows NULL but the generated mapping does not, so EF would drop a plain
                   // ISNULL; read through a scalar subquery, which EF treats as nullable.
                   Proficiency = context.Set<EmployeeSkillAssignment>()
                       .Where(p => p.EmployeeId == s.EmployeeId && p.SkillCode == s.SkillCode)
                       .Select(p => (decimal?)p.Proficiency)
                       .FirstOrDefault() ?? 1.0m,
                   LastUpdateUserId = s.LastUpdateUserId,
                   LastUpdateDate = s.LastUpdateDt,
                   RowVersion = s.RowVersion,
               }).ToListAsync(ct);

    public async Task<IReadOnlyList<EmployeeCreditCardDto>> GetCreditCardsAsync(int employeeId, CancellationToken ct = default) =>
        await (from c in context.Set<EmployeeCreditCard>().Where(c => c.EmployeeId == employeeId)
               join type in context.Set<CorpCreditCards>() on c.CreditCardTypeCode equals type.CreditCardTypeCd
               orderby c.CreditCardTypeCode, c.CreditCardNumber
               select new EmployeeCreditCardDto
               {
                   CreditCardTypeCode = c.CreditCardTypeCode.TrimEnd(),
                   CreditCardDescription = type.CreditCardDesc.TrimEnd(),
                   CreditCardNumber = c.CreditCardNumber.TrimEnd(),
                   ExpireDate = c.ExpireDate,
                   LastUpdateUserId = c.LastUpdateUserId,
                   LastUpdateDate = c.LastUpdateDateTime,
                   RowVersion = c.RowVersion,
               }).ToListAsync(ct);

    public async Task<IReadOnlyList<EmployeeCodeOption>> GetCreditCardTypesAsync(CancellationToken ct = default) =>
        await context.Set<CorpCreditCards>()
            .Where(c => c.ActiveInd == "Y")
            .OrderBy(c => c.CreditCardDesc)
            .Select(c => new EmployeeCodeOption(c.CreditCardTypeCd.TrimEnd(), c.CreditCardDesc.TrimEnd()))
            .ToListAsync(ct);

    // ---- Writes ----

    public Task<EmployeeSaveOutcome> SaveAsync(EmployeeSaveValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            ArgumentNullException.ThrowIfNull(values);
            var isAdd = values.EmployeeId is null;

            // The procedure sets comm_payable_ind on every update (default N); the commission flag of the Employee Sales
            // Quota screen is kept instead of being reset.
            var commissionPayable = isAdd
                ? "N"
                : await context.Set<Employee>()
                    .Where(e => e.EmployeeId == values.EmployeeId)
                    .Select(e => (string?)e.CommissionPayableIndicator)
                    .FirstOrDefaultAsync(ct) ?? "N";

            var parameters = new DynamicParameters();
            parameters.Add("emp_id", values.EmployeeId ?? 0);
            parameters.Add("dept_id", Ansi(values.DepartmentId, 6));
            parameters.Add("emp_title_cd", Ansi(values.TitleCode, 5));
            parameters.Add("active_ind", Ansi(values.ActiveIndicator, 1));
            parameters.Add("emp_last_name", Ansi(values.LastName, 30));
            parameters.Add("emp_first_name", Ansi(values.FirstName, 30));
            parameters.Add("emp_addr_1", Ansi(values.Address1, 100));
            parameters.Add("emp_addr_2", Ansi(values.Address2, 100));
            parameters.Add("emp_city", Ansi(values.City, 35));
            parameters.Add("emp_state", Ansi(values.State, 3));
            parameters.Add("emp_zip", Ansi(values.Zip, 9));
            parameters.Add("emp_country", Ansi(values.Country, 3));
            parameters.Add("comments", Ansi(values.Comments, 255));
            parameters.Add("emp_hire_dt", Ansi(SqlDate(values.HireDate), 30));
            parameters.Add("emp_term_dt", Ansi(SqlDate(values.TermDate), 30));
            parameters.Add("office_cd", Ansi(values.OfficeCode, 3));
            parameters.Add("company", Ansi(values.Company, 35));
            parameters.Add("zone", values.Region is { } region ? (short)region : (short?)null, DbType.Int16);
            parameters.Add("payroll_id_num", Ansi(values.PayrollId, 35));
            parameters.Add("reports_to", Ansi(values.ReportsTo?.ToString(CultureInfo.InvariantCulture), 10));
            parameters.Add("emp_email_addr", Ansi(values.Email, 50));
            parameters.Add("consultant_ind", Ansi(values.ConsultantIndicator, 1));
            parameters.Add("comm_payable_ind", Ansi(commissionPayable.Trim(), 1));
            parameters.Add("last_update_userid", userId);
            parameters.Add("isAdd", Ansi(isAdd ? "Y" : "N", 1));
            parameters.Add("emp_type_code", Ansi(values.EmployeeTypeCode, 4));
            parameters.Add("whse_id", values.WarehouseId ?? 0);
            parameters.Add("curr_timestamp", values.RowVersion, DbType.Binary, size: 8);
            parameters.Add("ship_to_hold_loc_ind", Ansi(values.ShipToHoldIndicator, 1));
            parameters.Add("reason_cd", Ansi(values.ReasonCode, 8));
            parameters.Add("reason_cd_type", Ansi(values.ReasonCode is null ? null : "EMP", 3));
            parameters.Add("reason_comment", Ansi(values.ReasonComments, 255));
            parameters.Add("emp_LAN_ID", Ansi(values.LanId, 50));
            parameters.Add("gps_source_cd", Ansi(values.GpsSourceCode, 2));
            parameters.Add("emp_employment_type_cd", Ansi(values.EmploymentTypeCode, 3));
            parameters.Add("gps_enabled", values.GpsEnabled, DbType.Boolean);
            parameters.Add("sp_Message", dbType: DbType.AnsiString, direction: ParameterDirection.Output, size: 5000);
            parameters.Add("dispatch_zone", values.DispatchZone is { } zone ? (short)zone : (short?)null, DbType.Int16);
            parameters.Add("payroll_email_addr", Ansi(values.PayrollEmail, 50));

            await dapper.ExecuteAsync(SaveProcedure, parameters, CommandType.StoredProcedure, ct);
            return isAdd ? ParseNewEmployee(parameters.Get<string?>("sp_Message")) : new EmployeeSaveOutcome(values.EmployeeId!.Value, values.WarehouseId);
        });

    public Task InsertCreditCardAsync(int employeeId, EmployeeCreditCardValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var card = new EmployeeCreditCard
            {
                CreditCardTypeCode = Truncate(values.TypeCode, 10)!,
                CreditCardNumber = Truncate(values.Number, 15)!,
                EmployeeId = employeeId,
                ExpireDate = values.ExpireDate.Date,
                LastUpdateUserId = userId,
                LastUpdateDateTime = DateTime.Now,
            };
            context.Add(card);
            try
            {
                return await context.SaveChangesAsync(ct);
            }
            finally
            {
                context.Entry(card).State = EntityState.Detached;
            }
        });

    public Task UpdateCreditCardAsync(int employeeId, EmployeeCreditCardValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var typeCode = Truncate(values.TypeCode, 10);
            var number = Truncate(values.Number, 15);
            var expireDate = values.ExpireDate.Date;
            var updated = await context.Set<EmployeeCreditCard>()
                .Where(c => c.EmployeeId == employeeId && c.CreditCardTypeCode == typeCode && c.CreditCardNumber == number && c.RowVersion == rowVersion)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(c => c.ExpireDate, expireDate)
                        .SetProperty(c => c.LastUpdateUserId, userId)
                        .SetProperty(c => c.LastUpdateDateTime, c => DateTime.Now),
                    ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException(ConflictMessage);
        });

    public Task DeleteCreditCardAsync(int employeeId, string typeCode, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var type = Truncate(typeCode, 10);
            var deleted = await context.Set<EmployeeCreditCard>()
                .Where(c => c.EmployeeId == employeeId && c.CreditCardTypeCode == type && c.RowVersion == rowVersion)
                .ExecuteDeleteAsync(ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException(ConflictMessage);
        });


    /// <summary>
    /// The message of a new employee ends with "&lt;{emp_id}&lt;{whse_id}" (legacy SaveEmployee splits it on '&lt;').
    /// </summary>
    public static EmployeeSaveOutcome ParseNewEmployee(string? message)
    {
        var parts = (message ?? string.Empty).Split('<');
        if (parts.Length >= 2 && int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var employeeId) && employeeId > 0)
        {
            int? warehouseId = parts.Length >= 3 && int.TryParse(parts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var warehouse) ? warehouse : null;
            return new EmployeeSaveOutcome(employeeId, warehouseId);
        }

        throw new InvalidOperationException("usp_employee_i_u_employee_profile did not return the id of the new employee.");
    }

    /// <summary>"yyyyMMdd HH:mm", a varchar date the procedure converts to smalldatetime whatever the server's date format.</summary>
    public static string? SqlDate(DateTime? value) =>
        value?.ToString("yyyyMMdd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>The employees of a search; a missing prefix or employee id is no filter.</summary>
    private static IQueryable<Employee> Filter(
        IQueryable<Employee> employees, int? employeeId, string? lastName, string? firstName, string? lanId, bool activeOnly)
    {
        if (employeeId is not null)
        {
            employees = employees.Where(e => e.EmployeeId == employeeId);
        }

        if (lastName is not null)
        {
            employees = employees.Where(e => EF.Functions.Like(e.LastName, lastName, "\\"));
        }

        if (firstName is not null)
        {
            employees = employees.Where(e => EF.Functions.Like(e.FirstName, firstName, "\\"));
        }

        if (lanId is not null)
        {
            employees = employees.Where(e => EF.Functions.Like(e.LanId!, lanId, "\\"));
        }

        return activeOnly ? employees.Where(e => e.ActiveInd == "Y") : employees;
    }

    /// <summary>The sort column in the requested direction, then emp_id; the default order ignores the direction.</summary>
    private static IQueryable<SearchRow> Order(IQueryable<SearchRow> rows, string? sortBy, bool descending) =>
        sortBy?.ToUpperInvariant() switch
        {
            "EMPLOYEEID" => By(rows, r => r.Employee.EmployeeId, descending),
            "LASTNAME" => By(rows, r => r.Employee.LastName, descending),
            "FIRSTNAME" => By(rows, r => r.Employee.FirstName, descending),
            "EMPLOYEETYPEDESCRIPTION" => By(rows, r => r.EmployeeType!.EmpTypeDesc, descending),
            "EMPLOYMENTTYPEDESCRIPTION" => By(rows, r => r.EmploymentType!.EmployeeEmploymentTypeDescription, descending),
            "DEPARTMENTDESCRIPTION" => By(rows, r => r.Department!.DeptDesc, descending),
            "TITLEDESCRIPTION" => By(rows, r => r.Title!.EmpTitleDesc, descending),
            "OFFICEDESCRIPTION" => By(rows, r => r.Office!.OfficeDesc, descending),
            "CITY" => By(rows, r => r.Employee.City, descending),
            "STATE" => By(rows, r => r.Employee.State, descending),
            "LANID" => By(rows, r => r.Employee.LanId, descending),
            "EMAIL" => By(rows, r => r.Employee.Email, descending),
            "ACTIVEINDICATOR" => By(rows, r => r.Employee.ActiveInd, descending),
            "HIREDATE" => By(rows, r => r.Employee.HireDate, descending),
            "TERMDATE" => By(rows, r => r.Employee.TerminationDate, descending),
            _ => rows.OrderBy(r => r.Employee.LastName).ThenBy(r => r.Employee.FirstName).ThenBy(r => r.Employee.EmployeeId),
        };

    private static IQueryable<SearchRow> By<TKey>(IQueryable<SearchRow> rows, Expression<Func<SearchRow, TKey>> key, bool descending) =>
        (descending ? rows.OrderByDescending(key) : rows.OrderBy(key)).ThenBy(r => r.Employee.EmployeeId);

    /// <summary>LIKE 'text%' with the wildcard characters of the text escaped; null when there is no text.</summary>
    private static string? Prefix(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return text.Trim()
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal) + "%";
    }

    /// <summary>The value cut to the length of the legacy parameter, as SQL Server cuts a longer varchar parameter.</summary>
    private static string? Truncate(string? value, int length) =>
        value is { Length: var actual } && actual > length ? value[..length] : value;

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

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
        catch (SqlException ex) when (ex.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The employee was changed since it was read.", ex);
        }
    }

    /// <summary>The SQL Server error of a Dapper call, or the one inside an EF DbUpdateException.</summary>
    private static SqlException? SqlError(Exception exception) =>
        exception as SqlException ?? (exception as DbUpdateException)?.InnerException as SqlException;

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));

    /// <summary>One employee of the list with the rows it is joined to, before the sort and the projection.</summary>
    private sealed class SearchRow
    {
        public Employee Employee { get; init; } = null!;

        public string? TypeCode { get; init; }

        public EmpType? EmployeeType { get; init; }

        public EmployeeEmploymentType? EmploymentType { get; init; }

        public Department? Department { get; init; }

        public EmpTitle? Title { get; init; }

        public Office? Office { get; init; }

        public Employee? Manager { get; init; }
    }
}
