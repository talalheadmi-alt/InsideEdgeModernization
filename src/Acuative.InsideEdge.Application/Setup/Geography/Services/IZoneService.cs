using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Domain.Setup.Geography;

namespace Acuative.InsideEdge.Application.Setup.Geography.Services;

public interface IZoneService : IGenericService<Zone, ZoneDto, CreateZoneRequest, UpdateZoneRequest>
{
}
