using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Employees;

/// <summary>
/// Employees (legacy menu "Employee", form EmployeeProfile) with its Phone Numbers, Skill Codes and Credit Cards tabs,
/// View History and the temporary password. Every route needs the "Employee" menu: View to read, Update to write.
/// There is no DELETE of an employee (the legacy form deactivates with Active? unchecked).
/// </summary>
internal sealed class EmployeeEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.Employee;
    private const string GetName = "GetEmployee";
    private const string GetPhonesName = "GetEmployeeTabPhones";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/employees")
            .WithTags("Employees")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetEmployeeList")
            .WithSummary("Search employees (legacy Employee_Search, paged): ?employeeId=, or the start of ?lastName=, ?firstName= or ?lanId=.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{employeeId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one employee (no password or SSN columns).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateEmployee")
            .WithSummary("Create an employee and its warehouse; mails a temporary password. 409 employee.same_name until allowSameName is true.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{employeeId:int}", UpdateAsync)
            .WithName("UpdateEmployee")
            .WithSummary("Update an employee. Send the rowVersion you read, and a reason code when a tracked field changes.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("{employeeId:int}/history", GetHistoryAsync)
            .WithName("GetEmployeeHistory")
            .WithSummary("The changes of the employee type, dates, consultant, active and employment type (emp_chg).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("{employeeId:int}/reset-password", ResetPasswordAsync)
            .WithName("ResetEmployeeFormPassword")
            .WithSummary("Mail a new temporary password to the employee (the password is never returned).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet("options", GetOptionsAsync)
            .WithName("GetEmployeeOptions")
            .WithSummary("The user's field-level permission of the address fields (operation empAddressControl).")
            .RequirePermission(Menu, PermissionLevel.View);

        MapPhones(group);
        MapSkills(group);
        MapCreditCards(group);
        MapLookups(group.MapGroup("lookups"));
    }

    private static void MapPhones(RouteGroupBuilder group)
    {
        group.MapGet("{employeeId:int}/phones", GetPhonesAsync)
            .WithName(GetPhonesName)
            .WithSummary("The employee (with the phone mask of its country) and its phone numbers.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("{employeeId:int}/phones", CreatePhoneAsync)
            .WithName("CreateEmployeeTabPhone")
            .WithSummary("Add a phone number (one per phone type; the number fills the phone mask).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("{employeeId:int}/phones/{phoneId:int}", UpdatePhoneAsync)
            .WithName("UpdateEmployeeTabPhone")
            .WithSummary("Change a phone number. Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapDelete("{employeeId:int}/phones/{phoneId:int}", DeletePhoneAsync)
            .WithName("DeleteEmployeeTabPhone")
            .WithSummary("Delete a phone number.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapSkills(RouteGroupBuilder group)
    {
        group.MapGet("{employeeId:int}/skills", GetSkillsAsync)
            .WithName("GetEmployeeTabSkills")
            .WithSummary("The skills of the employee.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("{employeeId:int}/skills", AddSkillAsync)
            .WithName("AddEmployeeTabSkill")
            .WithSummary("Add an active skill (proficiency 1.0 by default).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("{employeeId:int}/skills/{skillCode}", UpdateSkillAsync)
            .WithName("UpdateEmployeeTabSkill")
            .WithSummary("Change the proficiency or replace the skill. Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapDelete("{employeeId:int}/skills/{skillCode}", RemoveSkillAsync)
            .WithName("RemoveEmployeeTabSkill")
            .WithSummary("Remove a skill. Send its rowVersion in If-Match.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static void MapCreditCards(RouteGroupBuilder group)
    {
        group.MapGet("{employeeId:int}/credit-cards", GetCreditCardsAsync)
            .WithName("GetEmployeeTabCreditCards")
            .WithSummary("The corporate credit cards of the employee.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("{employeeId:int}/credit-cards", AddCreditCardAsync)
            .WithName("AddEmployeeTabCreditCard")
            .WithSummary("Add a credit card (active type, number, expiration date later than today).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("{employeeId:int}/credit-cards/{typeCode}", UpdateCreditCardAsync)
            .WithName("UpdateEmployeeTabCreditCard")
            .WithSummary("Change the expiration date of a card (the number is in the body). Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapDelete("{employeeId:int}/credit-cards/{typeCode}", RemoveCreditCardAsync)
            .WithName("RemoveEmployeeTabCreditCard")
            .WithSummary("Remove the card of the type whose rowVersion is in If-Match.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static void MapLookups(RouteGroupBuilder lookups)
    {
        lookups.MapGet("employee-types", GetEmployeeTypesAsync).WithName("GetEmployeeFormEmployeeTypes")
            .WithSummary("Active employee types with their Region and Dispatch Zone rules.").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("employment-types", GetEmploymentTypesAsync).WithName("GetEmployeeFormEmploymentTypes")
            .WithSummary("Active employment types with their consultant, employee type group and payroll e-mail flags.").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("titles", GetTitlesAsync).WithName("GetEmployeeFormTitles")
            .WithSummary("Active employee titles.").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("departments", GetDepartmentsAsync).WithName("GetEmployeeFormDepartments")
            .WithSummary("Active departments.").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("offices", GetOfficesAsync).WithName("GetEmployeeFormOffices")
            .WithSummary("Active offices.").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("regions", GetRegionsAsync).WithName("GetEmployeeFormRegions")
            .WithSummary("Active regions (zones).").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("dispatch-zones", GetDispatchZonesAsync).WithName("GetEmployeeFormDispatchZones")
            .WithSummary("Active dispatch zones.").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("gps-sources", GetGpsSourcesAsync).WithName("GetEmployeeFormGpsSources")
            .WithSummary("Active GPS sources (Vehicle needs an assigned truck).").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("reason-codes", GetReasonCodesAsync).WithName("GetEmployeeFormReasonCodes")
            .WithSummary("Active employee reason codes (type EMP).").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("reports-to", SearchReportsToAsync).WithName("GetEmployeeFormReportsTo")
            .WithSummary("Active employees by id or by the start of \"Last\" or \"Last, First\" (?search=); at most 50.").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("countries", GetCountriesAsync).WithName("GetEmployeeFormCountries")
            .WithSummary("Active countries with their zip and phone masks.").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("states", GetStatesAsync).WithName("GetEmployeeFormStates")
            .WithSummary("Active states, optionally of one country (?country=US).").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("phone-types", GetPhoneTypesAsync).WithName("GetEmployeeFormPhoneTypes")
            .WithSummary("Active phone types.").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("carriers", GetCarriersAsync).WithName("GetEmployeeFormCarriers")
            .WithSummary("Text message carriers.").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("skills", GetSkillOptionsAsync).WithName("GetEmployeeFormSkills")
            .WithSummary("Employee skill codes (only active ones can be added).").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("proficiencies", GetProficiencies).WithName("GetEmployeeFormProficiencies")
            .WithSummary("The skill proficiencies 0.5 to 3.0.").RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("credit-card-types", GetCreditCardTypesAsync).WithName("GetEmployeeFormCreditCardTypes")
            .WithSummary("Active corporate credit card types.").RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<EmployeeListItemDto>>, ProblemHttpResult>> GetListAsync(
        int? employeeId, string? lastName, string? firstName, string? lanId, bool? activeOnly, string? sortBy,
        [FromQuery(Name = "desc")] bool? descending, int? page, int? pageSize, IEmployeeService service, CancellationToken ct) =>
        (await service.SearchAsync(
            new EmployeeSearchRequest
            {
                EmployeeId = employeeId,
                LastName = lastName,
                FirstName = firstName,
                LanId = lanId,
                ActiveOnly = activeOnly ?? false,
                SortBy = sortBy,
                Descending = descending ?? false,
                Page = page ?? 1,
                PageSize = pageSize ?? 25
            },
            ct)).ToOk();

    private static async Task<Results<Ok<EmployeeDto>, ProblemHttpResult>> GetAsync(int employeeId, IEmployeeService service, CancellationToken ct) =>
        (await service.GetAsync(employeeId, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<EmployeeCreatedDto>, ProblemHttpResult>> CreateAsync(
        CreateEmployeeRequest request, IEmployeeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { employeeId = dto.Employee.EmployeeId });

    private static async Task<Results<Ok<EmployeeDto>, ProblemHttpResult>> UpdateAsync(
        int employeeId, UpdateEmployeeRequest request, IEmployeeService service, CancellationToken ct) =>
        (await service.UpdateAsync(employeeId, request, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<EmployeeHistoryDto>>, ProblemHttpResult>> GetHistoryAsync(
        int employeeId, IEmployeeService service, CancellationToken ct) =>
        (await service.GetHistoryAsync(employeeId, ct)).ToOk();

    private static async Task<Results<Ok<ResetPasswordResultDto>, ProblemHttpResult>> ResetPasswordAsync(
        int employeeId, IEmployeeLoginActivityService service, CancellationToken ct) =>
        (await service.ResetPasswordAsync(employeeId, ct)).ToOk();

    private static async Task<Ok<EmployeeOptions>> GetOptionsAsync(IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Results<Ok<EmployeePhonesDto>, ProblemHttpResult>> GetPhonesAsync(
        int employeeId, IEmployeePhoneService service, CancellationToken ct) =>
        (await service.GetPhonesAsync(employeeId, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<EmployeePhoneDto>, ProblemHttpResult>> CreatePhoneAsync(
        int employeeId, CreateEmployeePhoneRequest request, IEmployeePhoneService service, CancellationToken ct) =>
        (await service.CreateAsync(employeeId, request, ct)).ToCreated(GetPhonesName, dto => new { employeeId = dto.EmployeeId });

    private static async Task<Results<Ok<EmployeePhoneDto>, ProblemHttpResult>> UpdatePhoneAsync(
        int employeeId, int phoneId, UpdateEmployeePhoneRequest request, IEmployeePhoneService service, CancellationToken ct) =>
        (await service.UpdateAsync(employeeId, phoneId, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeletePhoneAsync(
        int employeeId, int phoneId, IEmployeePhoneService service, CancellationToken ct) =>
        (await service.DeleteAsync(employeeId, phoneId, ct)).ToNoContent();

    private static async Task<Results<Ok<IReadOnlyList<EmployeeSkillDto>>, ProblemHttpResult>> GetSkillsAsync(
        int employeeId, IEmployeeSkillService service, CancellationToken ct) =>
        (await service.GetAsync(employeeId, ct)).ToOk();

    private static async Task<Results<Ok<EmployeeSkillDto>, ProblemHttpResult>> AddSkillAsync(
        int employeeId, SaveEmployeeSkillRequest request, IEmployeeSkillService service, CancellationToken ct) =>
        (await service.AddAsync(employeeId, request, ct)).ToOk();

    private static async Task<Results<Ok<EmployeeSkillDto>, ProblemHttpResult>> UpdateSkillAsync(
        int employeeId, string skillCode, SaveEmployeeSkillRequest request, IEmployeeSkillService service, CancellationToken ct) =>
        (await service.UpdateAsync(employeeId, skillCode, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> RemoveSkillAsync(
        int employeeId, string skillCode, [FromHeader(Name = "If-Match")] string? ifMatch, IEmployeeSkillService service, CancellationToken ct) =>
        (await service.RemoveAsync(employeeId, skillCode, RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();

    private static async Task<Results<Ok<IReadOnlyList<EmployeeCreditCardDto>>, ProblemHttpResult>> GetCreditCardsAsync(
        int employeeId, IEmployeeCreditCardService service, CancellationToken ct) =>
        (await service.GetAsync(employeeId, ct)).ToOk();

    private static async Task<Results<Ok<EmployeeCreditCardDto>, ProblemHttpResult>> AddCreditCardAsync(
        int employeeId, CreateEmployeeCreditCardRequest request, IEmployeeCreditCardService service, CancellationToken ct) =>
        (await service.AddAsync(employeeId, request, ct)).ToOk();

    private static async Task<Results<Ok<EmployeeCreditCardDto>, ProblemHttpResult>> UpdateCreditCardAsync(
        int employeeId, string typeCode, UpdateEmployeeCreditCardRequest request, IEmployeeCreditCardService service, CancellationToken ct) =>
        (await service.UpdateAsync(employeeId, typeCode, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> RemoveCreditCardAsync(
        int employeeId, string typeCode, [FromHeader(Name = "If-Match")] string? ifMatch, IEmployeeCreditCardService service, CancellationToken ct) =>
        (await service.RemoveAsync(employeeId, typeCode, RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();

    private static async Task<Ok<IReadOnlyList<EmployeeTypeLookup>>> GetEmployeeTypesAsync(IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetEmployeeTypesAsync(ct));

    private static async Task<Ok<IReadOnlyList<EmploymentTypeLookup>>> GetEmploymentTypesAsync(IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetEmploymentTypesAsync(ct));

    private static async Task<Ok<IReadOnlyList<EmployeeCodeOption>>> GetTitlesAsync(IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetTitlesAsync(ct));

    private static async Task<Ok<IReadOnlyList<EmployeeCodeOption>>> GetDepartmentsAsync(IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetDepartmentsAsync(ct));

    private static async Task<Ok<IReadOnlyList<EmployeeCodeOption>>> GetOfficesAsync(IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOfficesAsync(ct));

    private static async Task<Ok<IReadOnlyList<RegionOption>>> GetRegionsAsync(IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetRegionsAsync(ct));

    private static async Task<Ok<IReadOnlyList<DispatchZoneOption>>> GetDispatchZonesAsync(IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetDispatchZonesAsync(ct));

    private static async Task<Ok<IReadOnlyList<EmployeeCodeOption>>> GetGpsSourcesAsync(IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetGpsSourcesAsync(ct));

    private static async Task<Ok<IReadOnlyList<EmployeeReasonOption>>> GetReasonCodesAsync(IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetReasonCodesAsync(ct));

    private static async Task<Ok<IReadOnlyList<EmployeeReportsToOption>>> SearchReportsToAsync(string? search, IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.SearchReportsToAsync(search, ct));

    private static async Task<Ok<IReadOnlyList<WarehouseCountryOption>>> GetCountriesAsync(IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetCountriesAsync(ct));

    private static async Task<Ok<IReadOnlyList<WarehouseStateOption>>> GetStatesAsync(string? country, IEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetStatesAsync(country, ct));

    private static async Task<Ok<IReadOnlyList<EmployeePhoneTypeOption>>> GetPhoneTypesAsync(IEmployeePhoneService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetPhoneTypesAsync(ct));

    private static async Task<Ok<IReadOnlyList<PhoneCarrierOption>>> GetCarriersAsync(IEmployeePhoneService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetCarriersAsync(ct));

    private static async Task<Ok<IReadOnlyList<EmployeeSkillOption>>> GetSkillOptionsAsync(IEmployeeSkillService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetSkillsAsync(ct));

    private static Ok<IReadOnlyList<SkillProficiencyOption>> GetProficiencies(IEmployeeSkillService service) =>
        TypedResults.Ok(service.GetProficiencies());

    private static async Task<Ok<IReadOnlyList<EmployeeCodeOption>>> GetCreditCardTypesAsync(IEmployeeCreditCardService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetTypesAsync(ct));
}
