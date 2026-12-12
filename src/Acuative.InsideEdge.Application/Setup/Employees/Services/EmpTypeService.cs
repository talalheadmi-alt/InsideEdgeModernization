using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Domain.Setup.Employees;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

public sealed class EmpTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<EmpType> reader,
    IValidator<CreateEmpTypeRequest> createValidator,
    IValidator<UpdateEmpTypeRequest> updateValidator)
    : GenericService<EmpType, EmpTypeDto, CreateEmpTypeRequest, UpdateEmpTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IEmpTypeService
{
}
