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

/// <summary>Client Receiving report subscriptions (legacy menu "Client Receiving Report"). DELETE removes the row like the legacy screen.</summary>
internal sealed class CcRptClientReceivingEndpoints : IEndpointGroup
{
    private const string GetName = "GetCcRptClientReceiving";
    private const string Menu = LegacyMenus.CcRptClientReceiving;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/automated-reports/client-receiving")
            .WithTags("Client Receiving Report")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCcRptClientReceivingList")
            .WithSummary("List Client Receiving reports (paged; search, sort and filter by field, for example ?clientId=19).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{recordId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Client Receiving report.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCcRptClientReceiving")
            .WithSummary("Create a Client Receiving report (the record id is generated).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{recordId:int}", UpdateAsync)
            .WithName("UpdateCcRptClientReceiving")
            .WithSummary("Update a Client Receiving report. Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{recordId:int}", DeleteAsync)
            .WithName("DeleteCcRptClientReceiving")
            .WithSummary("Delete a Client Receiving report. Send its rowVersion in If-Match.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("options", GetOptionsAsync)
            .WithName("GetCcRptClientReceivingOptions")
            .WithSummary("What the user may do besides View/Update: allowMultipleContracts (sub-form permission ReceivingAllowMultipleContracts).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("clients", GetClientsAsync)
            .WithName("GetCcRptClientReceivingClientOptions")
            .WithSummary("Clients, ordered by name.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("contracts", GetContractsAsync)
            .WithName("GetCcRptClientReceivingContractOptions")
            .WithSummary("Contracts of a client (?clientId=19) whose end date is in the future.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("subclients", GetSubclientsAsync)
            .WithName("GetCcRptClientReceivingSubclientOptions")
            .WithSummary("Active sub-clients of a client (?clientId=19).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("serial-attributes", GetSerialAttributesAsync)
            .WithName("GetCcRptClientReceivingSerialAttributeOptions")
            .WithSummary("Active serial attributes; id is \"templateId-attributeId\".")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("report-types", GetReportTypesAsync)
            .WithName("GetCcRptClientReceivingReportTypeOptions")
            .WithSummary("Report types (app_lookup RptClRecv_RptType).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("frequencies", () => TypedResults.Ok(AutomatedReportLists.Frequencies))
            .WithName("GetCcRptClientReceivingFrequencyOptions")
            .WithSummary("Report frequencies (legacy CLNINVFREQ).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("formats", () => TypedResults.Ok(AutomatedReportLists.Formats))
            .WithName("GetCcRptClientReceivingFormatOptions")
            .WithSummary("Report formats (legacy CLNINVTYPE).")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<CcRptClientReceivingDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICcRptClientReceivingService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CcRptClientReceivingDto>, ProblemHttpResult>> GetAsync(
        int recordId, ICcRptClientReceivingService service, CancellationToken ct) =>
        (await service.GetAsync([recordId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CcRptClientReceivingDto>, ProblemHttpResult>> CreateAsync(
        CreateCcRptClientReceivingRequest request, ICcRptClientReceivingService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { recordId = dto.RecordId });

    private static async Task<Results<Ok<CcRptClientReceivingDto>, ProblemHttpResult>> UpdateAsync(
        int recordId, UpdateCcRptClientReceivingRequest request, ICcRptClientReceivingService service, CancellationToken ct) =>
        (await service.UpdateAsync([recordId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int recordId, [FromHeader(Name = "If-Match")] string? ifMatch, ICcRptClientReceivingService service, CancellationToken ct) =>
        (await service.DeleteAsync([recordId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();

    private static async Task<Ok<AutomatedReportOptions>> GetOptionsAsync(ICcRptClientReceivingService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Ok<IReadOnlyList<ReportClientOption>>> GetClientsAsync(ICcRptClientReceivingService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetClientsAsync(ct));

    private static async Task<Ok<IReadOnlyList<ReportContractOption>>> GetContractsAsync(
        int clientId, ICcRptClientReceivingService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetContractsAsync(clientId, ct));

    private static async Task<Ok<IReadOnlyList<ReportSubclientOption>>> GetSubclientsAsync(
        int clientId, ICcRptClientReceivingService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetSubclientsAsync(clientId, ct));

    private static async Task<Ok<IReadOnlyList<SerialAttributeOption>>> GetSerialAttributesAsync(ICcRptClientReceivingService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetSerialAttributesAsync(ct));

    private static async Task<Ok<IReadOnlyList<AppLookupOption>>> GetReportTypesAsync(ICcRptClientReceivingService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetReportTypesAsync(ct));
}
