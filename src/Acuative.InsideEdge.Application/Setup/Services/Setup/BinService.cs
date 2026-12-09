using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class BinService(
    IUnitOfWork unitOfWork,
    IReadRepository<Bin> reader,
    IValidator<CreateBinRequest> createValidator,
    IValidator<UpdateBinRequest> updateValidator)
    : GenericService<Bin, BinDto, CreateBinRequest, UpdateBinRequest>(unitOfWork, reader, createValidator, updateValidator), IBinService
{
}
