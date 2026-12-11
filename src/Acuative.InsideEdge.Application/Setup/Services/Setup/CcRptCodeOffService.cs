using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class CcRptCodeOffService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<CcRptCodeOff> reader,
    IValidator<CreateCcRptCodeOffRequest> createValidator,
    IValidator<UpdateCcRptCodeOffRequest> updateValidator)
    : GenericService<CcRptCodeOff, CcRptCodeOffDto, CreateCcRptCodeOffRequest, UpdateCcRptCodeOffRequest>(unitOfWork, reader, createValidator, updateValidator), ICcRptCodeOffService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
