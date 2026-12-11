using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ReasonCodeService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<ReasonCode> reader,
    IValidator<CreateReasonCodeRequest> createValidator,
    IValidator<UpdateReasonCodeRequest> updateValidator)
    : GenericService<ReasonCode, ReasonCodeDto, CreateReasonCodeRequest, UpdateReasonCodeRequest>(unitOfWork, reader, createValidator, updateValidator), IReasonCodeService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
