using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Domain.Setup.AutomatedReports;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;

public sealed class CcRptClientInvLevelsService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<CcRptClientInvLevels> reader,
    IValidator<CreateCcRptClientInvLevelsRequest> createValidator,
    IValidator<UpdateCcRptClientInvLevelsRequest> updateValidator)
    : GenericService<CcRptClientInvLevels, CcRptClientInvLevelsDto, CreateCcRptClientInvLevelsRequest, UpdateCcRptClientInvLevelsRequest>(unitOfWork, reader, createValidator, updateValidator), ICcRptClientInvLevelsService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
