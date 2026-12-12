using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Domain.Setup.Employees;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

public interface ICorpCreditCardsService : IGenericService<CorpCreditCards, CorpCreditCardsDto, CreateCorpCreditCardsRequest, UpdateCorpCreditCardsRequest>
{
}
