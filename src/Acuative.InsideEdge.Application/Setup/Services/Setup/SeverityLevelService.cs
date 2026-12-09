using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class SeverityLevelService(
    IUnitOfWork unitOfWork,
    IReadRepository<SeverityLevel> reader,
    IValidator<CreateSeverityLevelRequest> createValidator,
    IValidator<UpdateSeverityLevelRequest> updateValidator)
    : GenericService<SeverityLevel, SeverityLevelDto, CreateSeverityLevelRequest, UpdateSeverityLevelRequest>(unitOfWork, reader, createValidator, updateValidator), ISeverityLevelService
{
}
