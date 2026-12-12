using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using Acuative.InsideEdge.Domain.Setup.Telecom;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Services;

public interface ICircuitInterfaceTypeService : IGenericService<CircuitInterfaceType, CircuitInterfaceTypeDto, CreateCircuitInterfaceTypeRequest, UpdateCircuitInterfaceTypeRequest>
{
}
