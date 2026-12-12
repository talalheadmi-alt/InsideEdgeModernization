using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Payroll.Contracts;
using Acuative.InsideEdge.Domain.Setup.Payroll;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Payroll.Services;

public sealed class HolidayService(
    IUnitOfWork unitOfWork,
    IReadRepository<Holiday> reader,
    IValidator<CreateHolidayRequest> createValidator,
    IValidator<UpdateHolidayRequest> updateValidator)
    : GenericService<Holiday, HolidayDto, CreateHolidayRequest, UpdateHolidayRequest>(unitOfWork, reader, createValidator, updateValidator), IHolidayService
{
}
