using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Domain.Setup.Labor;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Labor.Services;

public sealed class OrderLaborTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<OrderLaborType> reader,
    IValidator<CreateOrderLaborTypeRequest> createValidator,
    IValidator<UpdateOrderLaborTypeRequest> updateValidator)
    : GenericService<OrderLaborType, OrderLaborTypeDto, CreateOrderLaborTypeRequest, UpdateOrderLaborTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IOrderLaborTypeService
{
}
