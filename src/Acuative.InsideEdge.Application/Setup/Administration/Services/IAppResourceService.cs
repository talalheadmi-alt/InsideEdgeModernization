using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.Domain.Setup.Administration;

namespace Acuative.InsideEdge.Application.Setup.Administration.Services;

public interface IAppResourceService : IGenericService<AppResource, AppResourceDto, CreateAppResourceRequest, UpdateAppResourceRequest>
{
}
