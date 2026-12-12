using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Domain.Setup.Clients;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Services;

public sealed class ServiceTypeService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<ServiceType> reader,
    IValidator<CreateServiceTypeRequest> createValidator,
    IValidator<UpdateServiceTypeRequest> updateValidator)
    : GenericService<ServiceType, ServiceTypeDto, CreateServiceTypeRequest, UpdateServiceTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IServiceTypeService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
