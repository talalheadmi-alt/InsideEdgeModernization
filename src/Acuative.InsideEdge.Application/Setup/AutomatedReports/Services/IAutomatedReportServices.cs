using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Domain.Setup.AutomatedReports;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;

/// <summary>Lookups both report screens offer.</summary>
public interface IAutomatedReportLookups
{
    Task<IReadOnlyList<ReportClientOption>> GetClientsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ReportContractOption>> GetContractsAsync(int clientId, CancellationToken ct = default);

    Task<IReadOnlyList<SerialAttributeOption>> GetSerialAttributesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<AppLookupOption>> GetReportTypesAsync(CancellationToken ct = default);

    Task<AutomatedReportOptions> GetOptionsAsync(CancellationToken ct = default);
}

public interface ICcRptClientInventoryService
    : IGenericService<CcRptClientInventory, CcRptClientInventoryDto, CreateCcRptClientInventoryRequest, UpdateCcRptClientInventoryRequest>,
      IAutomatedReportLookups
{
    Task<IReadOnlyList<AppLookupOption>> GetShortageTypesAsync(CancellationToken ct = default);
}

public interface ICcRptClientReceivingService
    : IGenericService<CcRptClientReceiving, CcRptClientReceivingDto, CreateCcRptClientReceivingRequest, UpdateCcRptClientReceivingRequest>,
      IAutomatedReportLookups
{
    Task<IReadOnlyList<ReportSubclientOption>> GetSubclientsAsync(int clientId, CancellationToken ct = default);
}
