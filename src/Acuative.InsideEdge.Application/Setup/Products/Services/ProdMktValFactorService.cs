using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Domain.Setup.Products;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Services;

public sealed class ProdMktValFactorService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<ProdMktValFactor> reader,
    IValidator<CreateProdMktValFactorRequest> createValidator,
    IValidator<UpdateProdMktValFactorRequest> updateValidator)
    : GenericService<ProdMktValFactor, ProdMktValFactorDto, CreateProdMktValFactorRequest, UpdateProdMktValFactorRequest>(unitOfWork, reader, createValidator, updateValidator), IProdMktValFactorService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
