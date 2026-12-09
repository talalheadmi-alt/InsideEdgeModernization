using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class StockingStatusService(
    IUnitOfWork unitOfWork,
    IReadRepository<StockingStatus> reader,
    IValidator<CreateStockingStatusRequest> createValidator,
    IValidator<UpdateStockingStatusRequest> updateValidator)
    : GenericService<StockingStatus, StockingStatusDto, CreateStockingStatusRequest, UpdateStockingStatusRequest>(unitOfWork, reader, createValidator, updateValidator), IStockingStatusService
{
}
