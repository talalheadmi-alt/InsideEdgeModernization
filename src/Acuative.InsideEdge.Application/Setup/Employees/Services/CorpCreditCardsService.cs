using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Domain.Setup.Employees;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

public sealed class CorpCreditCardsService(
    IUnitOfWork unitOfWork,
    IReadRepository<CorpCreditCards> reader,
    IValidator<CreateCorpCreditCardsRequest> createValidator,
    IValidator<UpdateCorpCreditCardsRequest> updateValidator)
    : GenericService<CorpCreditCards, CorpCreditCardsDto, CreateCorpCreditCardsRequest, UpdateCorpCreditCardsRequest>(unitOfWork, reader, createValidator, updateValidator), ICorpCreditCardsService
{
}
