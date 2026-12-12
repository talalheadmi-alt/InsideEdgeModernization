using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Scheduling;

/// <summary>
/// Shift Template (legacy menu "EmpShiftTemplate", Maintain > Field Technicians): pick a technician, then keep its Shift
/// Parameter and its template rows. Not a setup table: hand-written endpoints. No delete: the legacy screen deleted only
/// rows that were not saved yet.
/// </summary>
internal sealed class ShiftTemplateEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.EmployeeShiftTemplate;
    private const string GetTechnicianName = "GetShiftTemplateTechnician";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/shift-templates")
            .WithTags("Shift Template")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("technicians", GetTechniciansAsync)
            .WithName("GetShiftTemplateTechnicians")
            .WithSummary("The legacy technician list (paged): TECH employees that are active with a 360 valid employment type or have a template. ?employeeId= for one; ?sortBy=&desc= to sort.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("technicians/search", SearchAsync)
            .WithName("SearchShiftTemplateTechnicians")
            .WithSummary("Technicians whose last name starts with the text (at most 200).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("technicians/{employeeId:int}", GetAsync)
            .WithName(GetTechnicianName)
            .WithSummary("The technician with its ARS Valid Ind, Shift Parameter and all its template rows.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("technicians/{employeeId:int}/parameter", CreateParameterAsync)
            .WithName("CreateShiftParameter")
            .WithSummary("Add the technician's Shift Parameter (one per technician) and set its ARS Valid Ind.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("technicians/{employeeId:int}/parameter", UpdateParameterAsync)
            .WithName("UpdateShiftParameter")
            .WithSummary("Change the technician's Shift Parameter and ARS Valid Ind. Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("technicians/{employeeId:int}/templates", CreateTemplateAsync)
            .WithName("CreateShiftTemplateRow")
            .WithSummary("Add one template row (the legacy Add button). It starts today or later; the technician needs a Shift Parameter.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("technicians/{employeeId:int}/templates/{templateId:int}", UpdateTemplateAsync)
            .WithName("UpdateShiftTemplateRow")
            .WithSummary("Change a template row: not after it ended; the current template only changes its end date, hours and costs. Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("technicians/{employeeId:int}/add-template", AddTemplateAsync)
            .WithName("AddShiftTemplate")
            .WithSummary("The legacy Add Template: one row per recurrence with the Shift Parameter values; the current template ends the day before the new start date.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("lookups/recurrences", GetRecurrencesAsync)
            .WithName("GetShiftTemplateRecurrences")
            .WithSummary("Active recurrences (emp_shift_recurrence).")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<ShiftTechnicianDto>>, ProblemHttpResult>> GetTechniciansAsync(
        int? employeeId, string? sortBy, bool? desc, int? page, int? pageSize, IShiftTemplateService service, CancellationToken ct) =>
        (await service.GetTechniciansAsync(employeeId, sortBy, desc ?? false, page ?? 1, pageSize ?? PageRequest.DefaultPageSize, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<EmployeeSearchResult>>> SearchAsync(string? lastName, IShiftTemplateService service, CancellationToken ct) =>
        TypedResults.Ok(await service.SearchTechniciansAsync(lastName, ct));

    private static async Task<Results<Ok<ShiftTemplateDetailsDto>, ProblemHttpResult>> GetAsync(
        int employeeId, IShiftTemplateService service, CancellationToken ct) =>
        (await service.GetAsync(employeeId, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ShiftParameterDto>, ProblemHttpResult>> CreateParameterAsync(
        int employeeId, SaveShiftParameterRequest request, IShiftTemplateService service, CancellationToken ct) =>
        (await service.CreateParameterAsync(employeeId, request, ct)).ToCreated(GetTechnicianName, dto => new { employeeId = dto.EmployeeId });

    private static async Task<Results<Ok<ShiftParameterDto>, ProblemHttpResult>> UpdateParameterAsync(
        int employeeId, SaveShiftParameterRequest request, IShiftTemplateService service, CancellationToken ct) =>
        (await service.UpdateParameterAsync(employeeId, request, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ShiftTemplateRowDto>, ProblemHttpResult>> CreateTemplateAsync(
        int employeeId, SaveShiftTemplateRowRequest request, IShiftTemplateService service, CancellationToken ct) =>
        (await service.CreateTemplateAsync(employeeId, request, ct)).ToCreated(GetTechnicianName, dto => new { employeeId = dto.EmployeeId });

    private static async Task<Results<Ok<ShiftTemplateRowDto>, ProblemHttpResult>> UpdateTemplateAsync(
        int employeeId, int templateId, SaveShiftTemplateRowRequest request, IShiftTemplateService service, CancellationToken ct) =>
        (await service.UpdateTemplateAsync(employeeId, templateId, request, ct)).ToOk();

    private static async Task<Results<Ok<ShiftTemplateDetailsDto>, ProblemHttpResult>> AddTemplateAsync(
        int employeeId, AddShiftTemplateRequest request, IShiftTemplateService service, CancellationToken ct) =>
        (await service.AddTemplateAsync(employeeId, request, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<ShiftRecurrenceOption>>> GetRecurrencesAsync(IShiftTemplateService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetRecurrencesAsync(ct));
}
