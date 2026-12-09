using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class EquipMountingService(IUnitOfWork unitOfWork, IReadRepository<EquipMounting> reader)
    : GenericService<EquipMounting, EquipMountingDto, CreateEquipMountingRequest, UpdateEquipMountingRequest>(unitOfWork, reader), IEquipMountingService
{
}
