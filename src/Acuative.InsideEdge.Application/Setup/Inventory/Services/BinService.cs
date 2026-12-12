using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Domain.Setup.Inventory;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Services;

public sealed class BinService(
    IUnitOfWork unitOfWork,
    IReadRepository<Bin> reader,
    IValidator<CreateBinRequest> createValidator,
    IValidator<UpdateBinRequest> updateValidator)
    : GenericService<Bin, BinDto, CreateBinRequest, UpdateBinRequest>(unitOfWork, reader, createValidator, updateValidator), IBinService
{
}
