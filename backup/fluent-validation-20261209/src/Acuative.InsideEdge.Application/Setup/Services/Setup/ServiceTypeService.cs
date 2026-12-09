using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ServiceTypeService(IUnitOfWork unitOfWork, IReadRepository<ServiceType> reader)
    : GenericService<ServiceType, ServiceTypeDto, CreateServiceTypeRequest, UpdateServiceTypeRequest>(unitOfWork, reader), IServiceTypeService
{
}
