using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class EmpTypeService(IUnitOfWork unitOfWork, IReadRepository<EmpType> reader)
    : GenericService<EmpType, EmpTypeDto, CreateEmpTypeRequest, UpdateEmpTypeRequest>(unitOfWork, reader), IEmpTypeService
{
}
