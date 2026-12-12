using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Domain.Setup.Clients;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Services;

public sealed class ClientAcctTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<ClientAcctType> reader,
    IValidator<CreateClientAcctTypeRequest> createValidator,
    IValidator<UpdateClientAcctTypeRequest> updateValidator)
    : GenericService<ClientAcctType, ClientAcctTypeDto, CreateClientAcctTypeRequest, UpdateClientAcctTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IClientAcctTypeService
{
    protected override Task<Error?> ValidateCreateAsync(CreateClientAcctTypeRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.GlAcctTypeCd));

    protected override Task<Error?> ValidateUpdateAsync(ClientAcctType existing, UpdateClientAcctTypeRequest request, CancellationToken ct) =>
        Task.FromResult(Check(request.GlAcctTypeCd));

    /// <summary>5026 (INVALID_GL): the GL Acct Type Cd mask 0000 needs four digits.</summary>
    private static Error? Check(string? glCode) =>
        string.IsNullOrWhiteSpace(glCode) || glCode.Trim() is { Length: 4 } code && code.All(char.IsAsciiDigit)
            ? null
            : ObjectValidator.Field(nameof(CreateClientAcctTypeRequest.GlAcctTypeCd), ErrorMessages.GlAccountTypeCodeInvalid);
}
