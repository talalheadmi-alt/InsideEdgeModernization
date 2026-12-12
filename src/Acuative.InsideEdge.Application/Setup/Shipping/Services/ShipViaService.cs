using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Services;

public sealed class ShipViaService(
    IAutomatedReportQueries clients,
    IUnitOfWork unitOfWork,
    IReadRepository<ShipVia> reader,
    IValidator<CreateShipViaRequest> createValidator,
    IValidator<UpdateShipViaRequest> updateValidator)
    : GenericService<ShipVia, ShipViaDto, CreateShipViaRequest, UpdateShipViaRequest>(unitOfWork, reader, createValidator, updateValidator), IShipViaService
{
    /// <summary>
    /// 5019 (INVALIDCLNTID): the legacy grid reads the contracts of the client (SQL_NEW_CONTRACT_NAME). A client without
    /// contracts is refused, and so is a contract that is not one of them (GenericMaintanceForm, ship_via cell check).
    /// </summary>
    protected override async Task<Error?> ValidateCreateAsync(CreateShipViaRequest request, CancellationToken ct)
    {
        if (request.ClientId is not { } clientId || string.IsNullOrWhiteSpace(request.ContractCd))
        {
            return null;
        }

        var contracts = await clients.GetContractCodesAsync(clientId, ct);
        if (contracts.Count == 0)
        {
            return ObjectValidator.Field(nameof(CreateShipViaRequest.ClientId), ErrorMessages.ClientNotFound);
        }

        var contract = request.ContractCd.Trim();
        return contracts.Any(code => string.Equals(code?.Trim(), contract, StringComparison.OrdinalIgnoreCase))
            ? null
            : ObjectValidator.Field(nameof(CreateShipViaRequest.ContractCd), AutomatedReportChecks.Format(ErrorMessages.ReportContractNotOfClient, contract));
    }
}
