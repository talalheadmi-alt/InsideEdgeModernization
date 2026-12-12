using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Domain.Setup.Inventory;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Services;

public interface IBinService : IGenericService<Bin, BinDto, CreateBinRequest, UpdateBinRequest>
{
}
