using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services;

public interface IEmpTitleService : IGenericService<EmpTitle, EmpTitleDto, CreateEmpTitleRequest, UpdateEmpTitleRequest>
{
}
