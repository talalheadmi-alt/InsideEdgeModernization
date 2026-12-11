using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ShipCarrierService(
    IUnitOfWork unitOfWork,
    IReadRepository<ShipCarrier> reader,
    IValidator<CreateShipCarrierRequest> createValidator,
    IValidator<UpdateShipCarrierRequest> updateValidator)
    : GenericService<ShipCarrier, ShipCarrierDto, CreateShipCarrierRequest, UpdateShipCarrierRequest>(unitOfWork, reader, createValidator, updateValidator), IShipCarrierService
{
    protected override Task<Error?> ValidateCreateAsync(CreateShipCarrierRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.CarrierWebAddr));

    protected override Task<Error?> ValidateUpdateAsync(ShipCarrier existing, UpdateShipCarrierRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.CarrierWebAddr));

    private static Error? Check(string? webAddress)
    {
        var errors = new FieldErrors();
        LegacyFieldChecks.WebAddress(errors, nameof(CreateShipCarrierRequest.CarrierWebAddr), webAddress);
        return errors.ToError();
    }
}
