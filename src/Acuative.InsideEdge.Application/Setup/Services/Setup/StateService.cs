using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class StateService(
    IUnitOfWork unitOfWork,
    IReadRepository<State> reader,
    IValidator<CreateStateRequest> createValidator,
    IValidator<UpdateStateRequest> updateValidator)
    : GenericService<State, StateDto, CreateStateRequest, UpdateStateRequest>(unitOfWork, reader, createValidator, updateValidator), IStateService
{
    protected override Task<Error?> ValidateCreateAsync(CreateStateRequest request, CancellationToken ct) =>
        CountryMustExistAsync(request.Country, ct);

    protected override Task<Error?> ValidateUpdateAsync(State existing, UpdateStateRequest request, CancellationToken ct) =>
        CountryMustExistAsync(request.Country, ct);

    private async Task<Error?> CountryMustExistAsync(string? country, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(country))
        {
            return null;
        }

        return await UnitOfWork.Repository<Country>().ExistsAsync([country.Trim()], ct)
            ? null
            : ObjectValidator.Field(nameof(CreateStateRequest.Country), ErrorMessages.CountryNotFound);
    }
}
