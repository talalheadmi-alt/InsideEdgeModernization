using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Domain.Setup.Products;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Services;

public sealed class ProdClassService(
    IUnitOfWork unitOfWork,
    IReadRepository<ProdClass> reader,
    IValidator<CreateProdClassRequest> createValidator,
    IValidator<UpdateProdClassRequest> updateValidator)
    : GenericService<ProdClass, ProdClassDto, CreateProdClassRequest, UpdateProdClassRequest>(unitOfWork, reader, createValidator, updateValidator), IProdClassService
{
}
