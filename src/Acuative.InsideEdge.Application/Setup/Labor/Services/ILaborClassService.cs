using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Domain.Setup.Labor;

namespace Acuative.InsideEdge.Application.Setup.Labor.Services;

public interface ILaborClassService : IGenericService<LaborClass, LaborClassDto, CreateLaborClassRequest, UpdateLaborClassRequest>
{
}
