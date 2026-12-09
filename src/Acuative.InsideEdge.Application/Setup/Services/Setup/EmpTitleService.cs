using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class EmpTitleService(
    IUnitOfWork unitOfWork,
    IReadRepository<EmpTitle> reader,
    IValidator<CreateEmpTitleRequest> createValidator,
    IValidator<UpdateEmpTitleRequest> updateValidator)
    : GenericService<EmpTitle, EmpTitleDto, CreateEmpTitleRequest, UpdateEmpTitleRequest>(unitOfWork, reader, createValidator, updateValidator), IEmpTitleService
{
}
