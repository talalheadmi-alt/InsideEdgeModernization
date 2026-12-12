using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Domain.Setup.Vendors;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Services;

public interface IVndrTypeService : IGenericService<VndrType, VndrTypeDto, CreateVndrTypeRequest, UpdateVndrTypeRequest>
{
}
