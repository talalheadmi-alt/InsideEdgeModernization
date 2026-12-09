using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class AppVersionService(
    IUnitOfWork unitOfWork,
    IReadRepository<AppVersion> reader,
    IValidator<CreateAppVersionRequest> createValidator,
    IValidator<UpdateAppVersionRequest> updateValidator)
    : GenericService<AppVersion, AppVersionDto, CreateAppVersionRequest, UpdateAppVersionRequest>(unitOfWork, reader, createValidator, updateValidator), IAppVersionService
{
}
