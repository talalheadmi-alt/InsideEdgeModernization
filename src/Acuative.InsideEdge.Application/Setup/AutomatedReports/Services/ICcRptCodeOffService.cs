using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Domain.Setup.AutomatedReports;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;

public interface ICcRptCodeOffService : IGenericService<CcRptCodeOff, CcRptCodeOffDto, CreateCcRptCodeOffRequest, UpdateCcRptCodeOffRequest>
{
}
