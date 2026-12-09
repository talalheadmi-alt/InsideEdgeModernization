using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class StatusService(IUnitOfWork unitOfWork, IReadRepository<Status> reader)
    : GenericService<Status, StatusDto, CreateStatusRequest, UpdateStatusRequest>(unitOfWork, reader), IStatusService
{
}
