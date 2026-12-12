using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.SharedKernel.Results;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Geography.Services;

public sealed class StateService(
    IUnitOfWork unitOfWork,
    IReadRepository<State> reader,
    IValidator<CreateStateRequest> createValidator,
    IValidator<UpdateStateRequest> updateValidator)
    : GenericService<State, StateDto, CreateStateRequest, UpdateStateRequest>(unitOfWork, reader, createValidator, updateValidator), IStateService
{
    protected override Task<Error?> ValidateCreateAsync(CreateStateRequest request, CancellationToken ct) =>
        CountryMustBeActiveAsync(request.Country, ct);

    /// <summary>The legacy grid checks the country when the cell is edited (5032), so an unchanged country is not checked again.</summary>
    protected override Task<Error?> ValidateUpdateAsync(State existing, UpdateStateRequest request, CancellationToken ct) =>
        string.Equals(existing.Country?.Trim(), request.Country?.Trim(), StringComparison.OrdinalIgnoreCase)
            ? Task.FromResult<Error?>(null)
            : CountryMustBeActiveAsync(request.Country, ct);

    /// <summary>5032 (INVALID_COUNTRY): the country must be in the active country list (SELECT country FROM country WHERE active_ind = 'Y').</summary>
    private async Task<Error?> CountryMustBeActiveAsync(string? country, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(country))
        {
            return null;
        }

        return await UnitOfWork.Repository<Country>().FindAsync([country.Trim()], ct) is { ActiveInd: ActiveFlag.Yes }
            ? null
            : ObjectValidator.Field(nameof(CreateStateRequest.Country), ErrorMessages.CountryNotActive);
    }
}
