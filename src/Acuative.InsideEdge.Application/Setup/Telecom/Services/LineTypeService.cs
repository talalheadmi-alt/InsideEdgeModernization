using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using Acuative.InsideEdge.Domain.Setup.Telecom;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Services;

public sealed class LineTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<LineType> reader,
    IValidator<CreateLineTypeRequest> createValidator,
    IValidator<UpdateLineTypeRequest> updateValidator)
    : GenericService<LineType, LineTypeDto, CreateLineTypeRequest, UpdateLineTypeRequest>(unitOfWork, reader, createValidator, updateValidator), ILineTypeService
{
}
