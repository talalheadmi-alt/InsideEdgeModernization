using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class PackageService(IUnitOfWork unitOfWork, IReadRepository<Package> reader)
    : GenericService<Package, PackageDto, CreatePackageRequest, UpdatePackageRequest>(unitOfWork, reader), IPackageService
{
}
