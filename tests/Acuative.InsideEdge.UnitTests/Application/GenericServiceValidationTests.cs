using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using Acuative.InsideEdge.Application.Setup.Telecom.Services;
using Acuative.InsideEdge.Application.Setup.Telecom.Validators;
using Acuative.InsideEdge.Domain.Setup.Telecom;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Create and update reject invalid requests with the validator messages before anything is read or saved.</summary>
public sealed class GenericServiceValidationTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];

    public GenericServiceValidationTests() => DependencyInjection.ConfigureValidation();

    private static (CarrierService Service, FakeUnitOfWork UnitOfWork) Create()
    {
        var unitOfWork = new FakeUnitOfWork();
        var service = new CarrierService(
            unitOfWork, new UnusedReadRepository<Carrier>(), new CreateCarrierRequestValidator(), new UpdateCarrierRequestValidator());
        return (service, unitOfWork);
    }

    [Fact]
    public async Task An_invalid_create_returns_the_field_messages_and_saves_nothing()
    {
        var (service, unitOfWork) = Create();

        var result = await service.CreateAsync(new CreateCarrierRequest { CarrierName = " ", CarrierCountry = "USAX" });

        Assert.True(result.IsFailure);
        Assert.Equal("validation.failed", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal("One or more fields are invalid.", result.Error.Message);
        Assert.NotNull(result.Error.ValidationErrors);
        Assert.Equal(["Carrier Name is required."], result.Error.ValidationErrors["CarrierName"]);
        Assert.Equal(["Use at most 3 characters."], result.Error.ValidationErrors["CarrierCountry"]);
        Assert.Equal(2, result.Error.ValidationErrors.Count);
        Assert.Equal(0, unitOfWork.Saves);
        Assert.Empty(unitOfWork.Set<Carrier>().Items);
    }

    [Fact]
    public async Task An_invalid_update_returns_before_the_record_is_read()
    {
        // FindAsync on the fake repository throws, so reaching it would fail the test.
        var (service, unitOfWork) = Create();

        var result = await service.UpdateAsync([1], new UpdateCarrierRequest { CarrierName = "Acme", CarrierCountry = "USA" });

        Assert.Equal("validation.failed", result.Error.Code);
        Assert.NotNull(result.Error.ValidationErrors);
        Assert.Equal(["Row Version is required."], Assert.Single(result.Error.ValidationErrors).Value);
        Assert.Equal("RowVersion", Assert.Single(result.Error.ValidationErrors).Key);
        Assert.Equal(0, unitOfWork.Saves);
    }

    [Fact]
    public async Task An_update_with_an_empty_row_version_still_needs_the_version()
    {
        var (service, _) = Create();

        var result = await service.UpdateAsync([1], new UpdateCarrierRequest { CarrierName = "Acme", CarrierCountry = "USA", RowVersion = [] });

        Assert.Equal("record.row_version_required", result.Error.Code);
    }

    [Fact]
    public async Task A_valid_update_passes_validation_and_reads_the_record()
    {
        var (service, _) = Create();

        // The fake repository cannot read, so a valid request gets past validation and stops there.
        await Assert.ThrowsAsync<NotSupportedException>(() =>
            service.UpdateAsync([1], new UpdateCarrierRequest { CarrierName = "Acme", CarrierCountry = "USA", RowVersion = Version }));
    }
}
