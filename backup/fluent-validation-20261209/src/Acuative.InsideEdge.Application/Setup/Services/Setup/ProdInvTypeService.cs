using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ProdInvTypeService(IUnitOfWork unitOfWork, IReadRepository<ProdInvType> reader)
    : GenericService<ProdInvType, ProdInvTypeDto, CreateProdInvTypeRequest, UpdateProdInvTypeRequest>(unitOfWork, reader), IProdInvTypeService
{
}
