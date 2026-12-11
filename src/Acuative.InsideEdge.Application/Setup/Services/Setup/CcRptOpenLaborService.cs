using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class CcRptOpenLaborService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<CcRptOpenLabor> reader,
    IValidator<CreateCcRptOpenLaborRequest> createValidator,
    IValidator<UpdateCcRptOpenLaborRequest> updateValidator)
    : GenericService<CcRptOpenLabor, CcRptOpenLaborDto, CreateCcRptOpenLaborRequest, UpdateCcRptOpenLaborRequest>(unitOfWork, reader, createValidator, updateValidator), ICcRptOpenLaborService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
