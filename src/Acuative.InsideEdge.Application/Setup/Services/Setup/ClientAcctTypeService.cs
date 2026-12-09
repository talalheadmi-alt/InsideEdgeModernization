using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ClientAcctTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<ClientAcctType> reader,
    IValidator<CreateClientAcctTypeRequest> createValidator,
    IValidator<UpdateClientAcctTypeRequest> updateValidator)
    : GenericService<ClientAcctType, ClientAcctTypeDto, CreateClientAcctTypeRequest, UpdateClientAcctTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IClientAcctTypeService
{
}
