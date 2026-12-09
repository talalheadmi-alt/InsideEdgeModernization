using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class WhseBinService(IUnitOfWork unitOfWork, IReadRepository<WhseBin> reader)
    : GenericService<WhseBin, WhseBinDto, CreateWhseBinRequest, UpdateWhseBinRequest>(unitOfWork, reader), IWhseBinService
{
}
