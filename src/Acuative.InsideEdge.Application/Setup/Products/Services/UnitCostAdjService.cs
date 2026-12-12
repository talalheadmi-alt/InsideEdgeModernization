using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Domain.Setup.Products;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Services;

public sealed class UnitCostAdjService(
    IUnitOfWork unitOfWork,
    IReadRepository<UnitCostAdj> reader,
    IValidator<CreateUnitCostAdjRequest> createValidator,
    IValidator<UpdateUnitCostAdjRequest> updateValidator)
    : GenericService<UnitCostAdj, UnitCostAdjDto, CreateUnitCostAdjRequest, UpdateUnitCostAdjRequest>(unitOfWork, reader, createValidator, updateValidator), IUnitCostAdjService
{
}
