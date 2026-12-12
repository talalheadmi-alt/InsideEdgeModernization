using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Services;

public sealed class PackageService(
    IUnitOfWork unitOfWork,
    IReadRepository<Package> reader,
    IValidator<CreatePackageRequest> createValidator,
    IValidator<UpdatePackageRequest> updateValidator)
    : GenericService<Package, PackageDto, CreatePackageRequest, UpdatePackageRequest>(unitOfWork, reader, createValidator, updateValidator), IPackageService
{
}
