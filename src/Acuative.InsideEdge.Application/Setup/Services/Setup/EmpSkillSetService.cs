using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class EmpSkillSetService(
    IUnitOfWork unitOfWork,
    IReadRepository<EmpSkillSet> reader,
    IValidator<CreateEmpSkillSetRequest> createValidator,
    IValidator<UpdateEmpSkillSetRequest> updateValidator)
    : GenericService<EmpSkillSet, EmpSkillSetDto, CreateEmpSkillSetRequest, UpdateEmpSkillSetRequest>(unitOfWork, reader, createValidator, updateValidator), IEmpSkillSetService
{
}
