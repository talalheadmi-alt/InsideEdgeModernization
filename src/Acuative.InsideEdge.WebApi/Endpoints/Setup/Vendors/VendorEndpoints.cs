using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Vendors;

/// <summary>
/// Vendors (legacy menu "Vendor") with the Vendor Employee and Vendor Contact popups, which need the legacy sub-form
/// permissions "Vendor Employee" and "Vendor Contact" of the menu. Hand-written; no DELETE of a vendor (deactivate with
/// activeInd = N).
/// </summary>
internal sealed class VendorEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.Vendor;
    private const string Employees = LegacyMenus.VendorEmployeeOperation;
    private const string Contacts = LegacyMenus.VendorContactOperation;
    private const string GetName = "GetVendor";
    private const string GetContactName = "GetVendorContact";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/vendors")
            .WithTags("Vendors")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetVendorList")
            .WithSummary("List vendors (paged; search, sort and filter by field, for example ?vndrId=12).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{vndrId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one vendor.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateVendor")
            .WithSummary("Create a vendor (the id is generated; Entered Date is today).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{vndrId:int}", UpdateAsync)
            .WithName("UpdateVendor")
            .WithSummary("Update a vendor. Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("options", GetOptionsAsync)
            .WithName("GetVendorOptions")
            .WithSummary("The user's sub-form permissions: employeePermission (Vendor Employee) and contactPermission (Vendor Contact).")
            .RequirePermission(Menu, PermissionLevel.View);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("vendor-types", GetVendorTypesAsync)
            .WithName("GetVendorTypeOptions")
            .WithSummary("Active vendor types.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("terms", GetTermsAsync)
            .WithName("GetVendorTermsOptions")
            .WithSummary("Active terms codes.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("countries", GetCountriesAsync)
            .WithName("GetVendorCountryOptions")
            .WithSummary("Active countries with their ZIP and phone masks.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("states", GetStatesAsync)
            .WithName("GetVendorStateOptions")
            .WithSummary("Active states, optionally of one country (?country=US).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("by-employee", FindByEmployeeAsync)
            .WithName("FindVendorsByEmployee")
            .WithSummary("Vendors of an employee (?empId=) or of employees whose last name starts with the text (?lastName=); at most 200 rows.")
            .RequirePermission(Menu, PermissionLevel.View);

        var employees = group.MapGroup("{vndrId:int}/employees");
        employees.MapGet("", GetEmployeesAsync)
            .WithName("GetVendorEmployees")
            .WithSummary("The employees assigned to the vendor.")
            .RequirePermission(Menu, Employees, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        employees.MapPost("", AddEmployeeAsync)
            .WithName("AddVendorEmployee")
            .WithSummary("Assign an employee (an active consultant of type TECH or TS not assigned to another vendor).")
            .RequirePermission(Menu, Employees, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        employees.MapDelete("{empId:int}", RemoveEmployeeAsync)
            .WithName("RemoveVendorEmployee")
            .WithSummary("Remove an employee from the vendor. Send the assignment's rowVersion in If-Match.")
            .RequirePermission(Menu, Employees, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapGet("lookups/employees", GetEmployeeCandidatesAsync)
            .WithName("GetVendorEmployeeOptions")
            .WithSummary("Employees that can be assigned to a vendor, with the vendor each one already has.")
            .RequirePermission(Menu, Employees, PermissionLevel.View);

        var contacts = group.MapGroup("{vndrId:int}/contacts");
        contacts.MapGet("", GetContactsAsync)
            .WithName("GetVendorContacts")
            .WithSummary("The vendor's contacts (without the vendor resources, type V-R).")
            .RequirePermission(Menu, Contacts, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        contacts.MapGet("{contactId:int}", GetContactAsync)
            .WithName(GetContactName)
            .WithSummary("One vendor contact with its phone numbers.")
            .RequirePermission(Menu, Contacts, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        contacts.MapPost("", CreateContactAsync)
            .WithName("CreateVendorContact")
            .WithSummary("Add a contact with its phone numbers.")
            .RequirePermission(Menu, Contacts, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        contacts.MapPut("{contactId:int}", UpdateContactAsync)
            .WithName("UpdateVendorContact")
            .WithSummary("Update a contact and its complete phone list (numbers left out are deleted). Send the rowVersions you read.")
            .RequirePermission(Menu, Contacts, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        contacts.MapDelete("{contactId:int}", DeleteContactAsync)
            .WithName("DeleteVendorContact")
            .WithSummary("Delete a contact and its phone numbers; refused while a purchase order uses it.")
            .RequirePermission(Menu, Contacts, PermissionLevel.Update)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapGet("lookups/contact-types", GetContactTypesAsync)
            .WithName("GetVendorContactTypeOptions")
            .WithSummary("Active contact types of vendor contacts (without the order contact types).")
            .RequirePermission(Menu, Contacts, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<VendorDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IVendorService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<VendorDto>, ProblemHttpResult>> GetAsync(int vndrId, IVendorService service, CancellationToken ct) =>
        (await service.GetAsync([vndrId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<VendorDto>, ProblemHttpResult>> CreateAsync(
        CreateVendorRequest request, IVendorService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { vndrId = dto.VndrId });

    private static async Task<Results<Ok<VendorDto>, ProblemHttpResult>> UpdateAsync(
        int vndrId, UpdateVendorRequest request, IVendorService service, CancellationToken ct) =>
        (await service.UpdateAsync([vndrId], request, ct)).ToOk();

    private static async Task<Ok<VendorOptions>> GetOptionsAsync(IVendorService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Ok<IReadOnlyList<VendorCodeOption>>> GetVendorTypesAsync(IVendorService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetVendorTypesAsync(ct));

    private static async Task<Ok<IReadOnlyList<VendorCodeOption>>> GetTermsAsync(IVendorService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetTermsAsync(ct));

    private static async Task<Ok<IReadOnlyList<WarehouseCountryOption>>> GetCountriesAsync(IVendorService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetCountriesAsync(ct));

    private static async Task<Ok<IReadOnlyList<WarehouseStateOption>>> GetStatesAsync(string? country, IVendorService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetStatesAsync(country, ct));

    private static async Task<Ok<IReadOnlyList<VendorEmployeeMatch>>> FindByEmployeeAsync(
        int? empId, string? lastName, IVendorService service, CancellationToken ct) =>
        TypedResults.Ok(await service.FindByEmployeeAsync(empId, lastName, ct));

    private static async Task<Results<Ok<IReadOnlyList<VendorEmployeeDto>>, ProblemHttpResult>> GetEmployeesAsync(
        int vndrId, IVendorEmployeeService service, CancellationToken ct) =>
        (await service.GetAsync(vndrId, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<VendorEmployeeCandidate>>> GetEmployeeCandidatesAsync(IVendorEmployeeService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetCandidatesAsync(ct));

    private static async Task<Results<Ok<VendorEmployeeDto>, ProblemHttpResult>> AddEmployeeAsync(
        int vndrId, AddVendorEmployeeRequest request, IVendorEmployeeService service, CancellationToken ct) =>
        (await service.AddAsync(vndrId, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> RemoveEmployeeAsync(
        int vndrId, int empId, [FromHeader(Name = "If-Match")] string? ifMatch, IVendorEmployeeService service, CancellationToken ct) =>
        (await service.RemoveAsync(vndrId, empId, RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();

    private static async Task<Results<Ok<IReadOnlyList<VendorContactSummary>>, ProblemHttpResult>> GetContactsAsync(
        int vndrId, IVendorContactService service, CancellationToken ct) =>
        (await service.GetAllAsync(vndrId, ct)).ToOk();

    private static async Task<Results<Ok<VendorContactDto>, ProblemHttpResult>> GetContactAsync(
        int vndrId, int contactId, IVendorContactService service, CancellationToken ct) =>
        (await service.GetAsync(vndrId, contactId, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<ContactTypeOption>>> GetContactTypesAsync(IVendorContactService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetContactTypesAsync(ct));

    private static async Task<Results<CreatedAtRoute<VendorContactDto>, ProblemHttpResult>> CreateContactAsync(
        int vndrId, SaveVendorContactRequest request, IVendorContactService service, CancellationToken ct) =>
        (await service.CreateAsync(vndrId, request, ct)).ToCreated(GetContactName, dto => new { vndrId = dto.VndrId, contactId = dto.ContactId });

    private static async Task<Results<Ok<VendorContactDto>, ProblemHttpResult>> UpdateContactAsync(
        int vndrId, int contactId, SaveVendorContactRequest request, IVendorContactService service, CancellationToken ct) =>
        (await service.UpdateAsync(vndrId, contactId, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteContactAsync(
        int vndrId, int contactId, IVendorContactService service, CancellationToken ct) =>
        (await service.DeleteAsync(vndrId, contactId, ct)).ToNoContent();
}
