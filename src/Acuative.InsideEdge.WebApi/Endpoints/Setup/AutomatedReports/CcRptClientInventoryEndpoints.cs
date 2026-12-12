using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.AutomatedReports;

/// <summary>Client Inventory report subscriptions (legacy menu "Client Inventory Report"). DELETE removes the row like the legacy screen.</summary>
internal sealed class CcRptClientInventoryEndpoints : IEndpointGroup
{
    private const string GetName = "GetCcRptClientInventory";
    private const string Menu = LegacyMenus.CcRptClientInventory;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/automated-reports/client-inventory")
            .WithTags("Client Inventory Report")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCcRptClientInventoryList")
            .WithSummary("List Client Inventory reports (paged; search, sort and filter by field, for example ?clientId=19).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{recordId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Client Inventory report.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCcRptClientInventory")
            .WithSummary("Create a Client Inventory report (the record id is generated).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{recordId:int}", UpdateAsync)
            .WithName("UpdateCcRptClientInventory")
            .WithSummary("Update a Client Inventory report. Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{recordId:int}", DeleteAsync)
            .WithName("DeleteCcRptClientInventory")
            .WithSummary("Delete a Client Inventory report. Send its rowVersion in If-Match.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("options", GetOptionsAsync)
            .WithName("GetCcRptClientInventoryOptions")
            .WithSummary("What the user may do besides View/Update: allowMultipleContracts (sub-form permission AllowMultipleContracts).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("clients", GetClientsAsync)
            .WithName("GetCcRptClientInventoryClientOptions")
            .WithSummary("Clients, ordered by name.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("contracts", GetContractsAsync)
            .WithName("GetCcRptClientInventoryContractOptions")
            .WithSummary("Contracts of a client (?clientId=19) whose end date is in the future.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("serial-attributes", GetSerialAttributesAsync)
            .WithName("GetCcRptClientInventorySerialAttributeOptions")
            .WithSummary("Active serial attributes; id is \"templateId-attributeId\".")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("report-types", GetReportTypesAsync)
            .WithName("GetCcRptClientInventoryReportTypeOptions")
            .WithSummary("Report types (app_lookup RptClInv_RptType).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("shortage-types", GetShortageTypesAsync)
            .WithName("GetCcRptClientInventoryShortageOptions")
            .WithSummary("Only Shortages values (app_lookup RptClInv_Shortage).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("frequencies", () => TypedResults.Ok(AutomatedReportLists.Frequencies))
            .WithName("GetCcRptClientInventoryFrequencyOptions")
            .WithSummary("Report frequencies (legacy CLNINVFREQ).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("formats", () => TypedResults.Ok(AutomatedReportLists.Formats))
            .WithName("GetCcRptClientInventoryFormatOptions")
            .WithSummary("Report formats (legacy CLNINVTYPE).")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<CcRptClientInventoryDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICcRptClientInventoryService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CcRptClientInventoryDto>, ProblemHttpResult>> GetAsync(
        int recordId, ICcRptClientInventoryService service, CancellationToken ct) =>
        (await service.GetAsync([recordId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CcRptClientInventoryDto>, ProblemHttpResult>> CreateAsync(
        CreateCcRptClientInventoryRequest request, ICcRptClientInventoryService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { recordId = dto.RecordId });

    private static async Task<Results<Ok<CcRptClientInventoryDto>, ProblemHttpResult>> UpdateAsync(
        int recordId, UpdateCcRptClientInventoryRequest request, ICcRptClientInventoryService service, CancellationToken ct) =>
        (await service.UpdateAsync([recordId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int recordId, [FromHeader(Name = "If-Match")] string? ifMatch, ICcRptClientInventoryService service, CancellationToken ct) =>
        (await service.DeleteAsync([recordId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();

    private static async Task<Ok<AutomatedReportOptions>> GetOptionsAsync(ICcRptClientInventoryService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Ok<IReadOnlyList<ReportClientOption>>> GetClientsAsync(ICcRptClientInventoryService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetClientsAsync(ct));

    private static async Task<Ok<IReadOnlyList<ReportContractOption>>> GetContractsAsync(
        int clientId, ICcRptClientInventoryService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetContractsAsync(clientId, ct));

    private static async Task<Ok<IReadOnlyList<SerialAttributeOption>>> GetSerialAttributesAsync(ICcRptClientInventoryService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetSerialAttributesAsync(ct));

    private static async Task<Ok<IReadOnlyList<AppLookupOption>>> GetReportTypesAsync(ICcRptClientInventoryService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetReportTypesAsync(ct));

    private static async Task<Ok<IReadOnlyList<AppLookupOption>>> GetShortageTypesAsync(ICcRptClientInventoryService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetShortageTypesAsync(ct));
}
