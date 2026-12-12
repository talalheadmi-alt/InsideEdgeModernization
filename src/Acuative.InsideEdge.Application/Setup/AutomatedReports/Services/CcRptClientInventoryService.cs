using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Persistence;
using Acuative.InsideEdge.Domain.Setup.AutomatedReports;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;

/// <summary>
/// Client Inventory report subscriptions (legacy MaintainUnified, ClientInventoryReport mode; usp_cc_rpt_client_inventory_i_u
/// and _d). DELETE removes the row like the legacy Delete button; the Active check box is an ordinary field.
/// The contract is required and single unless the user has Update on the "AllowMultipleContracts" sub-form permission.
/// </summary>
public sealed class CcRptClientInventoryService(
    IUnitOfWork unitOfWork,
    IReadRepository<CcRptClientInventory> reader,
    IValidator<CreateCcRptClientInventoryRequest> createValidator,
    IValidator<UpdateCcRptClientInventoryRequest> updateValidator,
    IAutomatedReportQueries queries,
    IPermissionService permissions,
    ICurrentUser currentUser)
    : GenericService<CcRptClientInventory, CcRptClientInventoryDto, CreateCcRptClientInventoryRequest, UpdateCcRptClientInventoryRequest>(
        unitOfWork, reader, createValidator, updateValidator), ICcRptClientInventoryService
{
    public override Task<Result<CcRptClientInventoryDto>> CreateAsync(CreateCcRptClientInventoryRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        AutomatedReportChecks.Normalize(request, isCreate: true);
        return base.CreateAsync(request, ct);
    }

    public override Task<Result<CcRptClientInventoryDto>> UpdateAsync(object[] key, UpdateCcRptClientInventoryRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        AutomatedReportChecks.Normalize(request, isCreate: false);
        return base.UpdateAsync(key, request, ct);
    }

    public Task<IReadOnlyList<ReportClientOption>> GetClientsAsync(CancellationToken ct = default) => queries.GetClientsAsync(ct);

    public Task<IReadOnlyList<ReportContractOption>> GetContractsAsync(int clientId, CancellationToken ct = default) =>
        queries.GetActiveContractsAsync(clientId, ct);

    public Task<IReadOnlyList<SerialAttributeOption>> GetSerialAttributesAsync(CancellationToken ct = default) =>
        queries.GetSerialAttributesAsync(ct);

    public Task<IReadOnlyList<AppLookupOption>> GetReportTypesAsync(CancellationToken ct = default) =>
        queries.GetAppLookupAsync(AutomatedReportLists.InventoryReportTypeGroup, ct);

    public Task<IReadOnlyList<AppLookupOption>> GetShortageTypesAsync(CancellationToken ct = default) =>
        queries.GetAppLookupAsync(AutomatedReportLists.InventoryShortageGroup, ct);

    public async Task<AutomatedReportOptions> GetOptionsAsync(CancellationToken ct = default) =>
        new(await AllowsMultipleContractsAsync(ct));

    protected override Task<Error?> ValidateCreateAsync(CreateCcRptClientInventoryRequest request, CancellationToken ct) =>
        CheckAsync(request, ct);

    protected override Task<Error?> ValidateUpdateAsync(CcRptClientInventory existing, UpdateCcRptClientInventoryRequest request, CancellationToken ct) =>
        CheckAsync(request, ct);

    private async Task<Error?> CheckAsync(ICcRptClientInventoryRequest request, CancellationToken ct)
    {
        var errors = new FieldErrors();
        await AutomatedReportChecks.CheckAsync(
            errors, request, queries, await AllowsMultipleContractsAsync(ct), AutomatedReportLists.InventoryReportTypeGroup, ct);
        AutomatedReportChecks.CheckFlag(errors, nameof(request.IncludeSubWhse), request.IncludeSubWhse);
        AutomatedReportChecks.CheckFlag(errors, nameof(request.IncludeField), request.IncludeField);
        AutomatedReportChecks.CheckFlag(errors, nameof(request.IncludeVendor), request.IncludeVendor);
        AutomatedReportChecks.CheckFlag(errors, nameof(request.IncludeClientPo), request.IncludeClientPo);
        await AutomatedReportChecks.CheckLookupAsync(
            errors, nameof(request.OnlyShortages), request.OnlyShortages, AutomatedReportLists.InventoryShortageGroup, queries, ct);
        return errors.ToError();
    }

    private Task<bool> AllowsMultipleContractsAsync(CancellationToken ct) =>
        AutomatedReportChecks.AllowsMultipleContractsAsync(
            permissions, currentUser, LegacyMenus.CcRptClientInventory, LegacyMenus.ClientInventoryAllowMultipleContracts, ct);
}
