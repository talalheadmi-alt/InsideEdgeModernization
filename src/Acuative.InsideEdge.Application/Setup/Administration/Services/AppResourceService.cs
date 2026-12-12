using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.Domain.Setup.Administration;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Administration.Services;

public sealed class AppResourceService(
    IUnitOfWork unitOfWork,
    IReadRepository<AppResource> reader,
    IValidator<CreateAppResourceRequest> createValidator,
    IValidator<UpdateAppResourceRequest> updateValidator)
    : GenericService<AppResource, AppResourceDto, CreateAppResourceRequest, UpdateAppResourceRequest>(unitOfWork, reader, createValidator, updateValidator), IAppResourceService
{
}
