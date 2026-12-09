using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class LineTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<LineType> reader,
    IValidator<CreateLineTypeRequest> createValidator,
    IValidator<UpdateLineTypeRequest> updateValidator)
    : GenericService<LineType, LineTypeDto, CreateLineTypeRequest, UpdateLineTypeRequest>(unitOfWork, reader, createValidator, updateValidator), ILineTypeService
{
}
