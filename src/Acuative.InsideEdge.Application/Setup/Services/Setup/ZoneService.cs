using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ZoneService(
    IUnitOfWork unitOfWork,
    IReadRepository<Zone> reader,
    IValidator<CreateZoneRequest> createValidator,
    IValidator<UpdateZoneRequest> updateValidator)
    : GenericService<Zone, ZoneDto, CreateZoneRequest, UpdateZoneRequest>(unitOfWork, reader, createValidator, updateValidator), IZoneService
{
}
