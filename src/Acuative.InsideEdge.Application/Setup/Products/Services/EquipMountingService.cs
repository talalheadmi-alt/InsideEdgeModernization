using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Domain.Setup.Products;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Products.Services;

public sealed class EquipMountingService(
    IUnitOfWork unitOfWork,
    IReadRepository<EquipMounting> reader,
    IValidator<CreateEquipMountingRequest> createValidator,
    IValidator<UpdateEquipMountingRequest> updateValidator)
    : GenericService<EquipMounting, EquipMountingDto, CreateEquipMountingRequest, UpdateEquipMountingRequest>(unitOfWork, reader, createValidator, updateValidator), IEquipMountingService
{
}
