using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Domain.Setup.AutomatedReports;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;

public sealed class CcRptProjectStatusService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<CcRptProjectStatus> reader,
    IValidator<CreateCcRptProjectStatusRequest> createValidator,
    IValidator<UpdateCcRptProjectStatusRequest> updateValidator)
    : GenericService<CcRptProjectStatus, CcRptProjectStatusDto, CreateCcRptProjectStatusRequest, UpdateCcRptProjectStatusRequest>(unitOfWork, reader, createValidator, updateValidator), ICcRptProjectStatusService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
