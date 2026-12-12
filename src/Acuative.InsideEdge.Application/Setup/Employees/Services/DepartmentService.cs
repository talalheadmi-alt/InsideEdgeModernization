using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Domain.Setup.Employees;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

public sealed class DepartmentService(
    IUnitOfWork unitOfWork,
    IReadRepository<Department> reader,
    IValidator<CreateDepartmentRequest> createValidator,
    IValidator<UpdateDepartmentRequest> updateValidator)
    : GenericService<Department, DepartmentDto, CreateDepartmentRequest, UpdateDepartmentRequest>(unitOfWork, reader, createValidator, updateValidator), IDepartmentService
{
}
