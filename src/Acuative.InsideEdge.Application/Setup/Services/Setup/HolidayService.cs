using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class HolidayService(
    IUnitOfWork unitOfWork,
    IReadRepository<Holiday> reader,
    IValidator<CreateHolidayRequest> createValidator,
    IValidator<UpdateHolidayRequest> updateValidator)
    : GenericService<Holiday, HolidayDto, CreateHolidayRequest, UpdateHolidayRequest>(unitOfWork, reader, createValidator, updateValidator), IHolidayService
{
}
