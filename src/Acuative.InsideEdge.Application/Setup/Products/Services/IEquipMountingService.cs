using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Domain.Setup.Products;

namespace Acuative.InsideEdge.Application.Setup.Products.Services;

public interface IEquipMountingService : IGenericService<EquipMounting, EquipMountingDto, CreateEquipMountingRequest, UpdateEquipMountingRequest>
{
}
