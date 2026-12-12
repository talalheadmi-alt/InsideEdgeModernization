using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Domain.Setup.Scheduling;

namespace Acuative.InsideEdge.Application.Setup.Scheduling.Services;

public interface IConfirmedApptmtService : IGenericService<ConfirmedApptmt, ConfirmedApptmtDto, CreateConfirmedApptmtRequest, UpdateConfirmedApptmtRequest>
{
}
