using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class CcRptShippedService(
    IUnitOfWork unitOfWork,
    IReadRepository<CcRptShipped> reader,
    IValidator<CreateCcRptShippedRequest> createValidator,
    IValidator<UpdateCcRptShippedRequest> updateValidator)
    : GenericService<CcRptShipped, CcRptShippedDto, CreateCcRptShippedRequest, UpdateCcRptShippedRequest>(unitOfWork, reader, createValidator, updateValidator), ICcRptShippedService
{
}
