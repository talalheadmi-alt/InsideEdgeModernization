using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Domain.Setup.Products;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Services;

public sealed class ProdTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<ProdType> reader,
    IValidator<CreateProdTypeRequest> createValidator,
    IValidator<UpdateProdTypeRequest> updateValidator)
    : GenericService<ProdType, ProdTypeDto, CreateProdTypeRequest, UpdateProdTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IProdTypeService
{
}
