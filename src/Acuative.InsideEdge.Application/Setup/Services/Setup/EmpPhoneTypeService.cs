using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class EmpPhoneTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<EmpPhoneType> reader,
    IValidator<CreateEmpPhoneTypeRequest> createValidator,
    IValidator<UpdateEmpPhoneTypeRequest> updateValidator)
    : GenericService<EmpPhoneType, EmpPhoneTypeDto, CreateEmpPhoneTypeRequest, UpdateEmpPhoneTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IEmpPhoneTypeService
{
}
