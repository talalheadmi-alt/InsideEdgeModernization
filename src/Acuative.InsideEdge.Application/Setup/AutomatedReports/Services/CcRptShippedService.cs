using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Domain.Setup.AutomatedReports;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;

public sealed class CcRptShippedService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<CcRptShipped> reader,
    IValidator<CreateCcRptShippedRequest> createValidator,
    IValidator<UpdateCcRptShippedRequest> updateValidator)
    : GenericService<CcRptShipped, CcRptShippedDto, CreateCcRptShippedRequest, UpdateCcRptShippedRequest>(unitOfWork, reader, createValidator, updateValidator), ICcRptShippedService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
