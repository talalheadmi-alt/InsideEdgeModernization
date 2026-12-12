using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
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
/// Client Receiving report subscriptions (legacy MaintainUnified, ClientReceivingReport mode; usp_CcRptClientReceiving_i_u
/// and _d). DELETE removes the row like the legacy Delete button; the Active check box is an ordinary field.
/// The contract is required and single unless the user has Update on "ReceivingAllowMultipleContracts".
/// Sub-clients are optional, any number, and must belong to the client.
/// </summary>
public sealed class CcRptClientReceivingService(
    IUnitOfWork unitOfWork,
    IReadRepository<CcRptClientReceiving> reader,
    IValidator<CreateCcRptClientReceivingRequest> createValidator,
    IValidator<UpdateCcRptClientReceivingRequest> updateValidator,
    IAutomatedReportQueries queries,
    IPermissionService permissions,
    ICurrentUser currentUser)
    : GenericService<CcRptClientReceiving, CcRptClientReceivingDto, CreateCcRptClientReceivingRequest, UpdateCcRptClientReceivingRequest>(
        unitOfWork, reader, createValidator, updateValidator), ICcRptClientReceivingService
{
    public override Task<Result<CcRptClientReceivingDto>> CreateAsync(CreateCcRptClientReceivingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Normalize(request, isCreate: true);
        return base.CreateAsync(request, ct);
    }

    public override Task<Result<CcRptClientReceivingDto>> UpdateAsync(object[] key, UpdateCcRptClientReceivingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Normalize(request, isCreate: false);
        return base.UpdateAsync(key, request, ct);
    }

    public Task<IReadOnlyList<ReportClientOption>> GetClientsAsync(CancellationToken ct = default) => queries.GetClientsAsync(ct);

    public Task<IReadOnlyList<ReportContractOption>> GetContractsAsync(int clientId, CancellationToken ct = default) =>
        queries.GetActiveContractsAsync(clientId, ct);

    public Task<IReadOnlyList<ReportSubclientOption>> GetSubclientsAsync(int clientId, CancellationToken ct = default) =>
        queries.GetActiveSubclientsAsync(clientId, ct);

    public Task<IReadOnlyList<SerialAttributeOption>> GetSerialAttributesAsync(CancellationToken ct = default) =>
        queries.GetSerialAttributesAsync(ct);

    public Task<IReadOnlyList<AppLookupOption>> GetReportTypesAsync(CancellationToken ct = default) =>
        queries.GetAppLookupAsync(AutomatedReportLists.ReceivingReportTypeGroup, ct);

    public async Task<AutomatedReportOptions> GetOptionsAsync(CancellationToken ct = default) =>
        new(await AllowsMultipleContractsAsync(ct));

    protected override Task<Error?> ValidateCreateAsync(CreateCcRptClientReceivingRequest request, CancellationToken ct) =>
        CheckAsync(request, ct);

    protected override Task<Error?> ValidateUpdateAsync(CcRptClientReceiving existing, UpdateCcRptClientReceivingRequest request, CancellationToken ct) =>
        CheckAsync(request, ct);

    internal static void Normalize(ICcRptClientReceivingRequest request, bool isCreate)
    {
        AutomatedReportChecks.Normalize(request, isCreate);
        request.SubclientId = AutomatedReportChecks.JoinList(request.SubclientId, upper: false);
    }

    private async Task<Error?> CheckAsync(ICcRptClientReceivingRequest request, CancellationToken ct)
    {
        var errors = new FieldErrors();
        await AutomatedReportChecks.CheckAsync(
            errors, request, queries, await AllowsMultipleContractsAsync(ct), AutomatedReportLists.ReceivingReportTypeGroup, ct);
        AutomatedReportChecks.CheckFlag(errors, nameof(request.IncludeRma), request.IncludeRma);

        var subclients = AutomatedReportChecks.SplitList(request.SubclientId);
        if (subclients.Count > 0)
        {
            var known = (await queries.GetSubclientIdsAsync(request.ClientId!.Value, ct)).ToHashSet();
            foreach (var subclient in subclients)
            {
                if (!int.TryParse(subclient, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || !known.Contains(id))
                {
                    errors.Add(nameof(request.SubclientId), AutomatedReportChecks.Format(ErrorMessages.ReportSubclientNotOfClient, subclient));
                }
            }
        }

        return errors.ToError();
    }

    private Task<bool> AllowsMultipleContractsAsync(CancellationToken ct) =>
        AutomatedReportChecks.AllowsMultipleContractsAsync(
            permissions, currentUser, LegacyMenus.CcRptClientReceiving, LegacyMenus.ClientReceivingAllowMultipleContracts, ct);
}
