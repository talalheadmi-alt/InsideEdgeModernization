using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Domain.Setup.AutomatedReports;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;

public interface ICcRptOpenLaborService : IGenericService<CcRptOpenLabor, CcRptOpenLaborDto, CreateCcRptOpenLaborRequest, UpdateCcRptOpenLaborRequest>
{
}
