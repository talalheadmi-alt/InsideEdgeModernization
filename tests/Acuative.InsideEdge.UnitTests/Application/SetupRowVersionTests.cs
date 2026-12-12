using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Validators;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Application.Setup.Vendors.Services;
using Acuative.InsideEdge.Application.Setup.Vendors.Validators;
using Acuative.InsideEdge.Domain.Setup.Inventory;
using Acuative.InsideEdge.Domain.Setup.Vendors;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// Preservation checks for the backend naming cleanup: row-version concurrency of vendor types and warehouse bins.
/// A save that hits a changed row is a 409 conflict, a missing version is rejected, and vendor type delete deactivates.
/// </summary>
public sealed class SetupRowVersionTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];

    public SetupRowVersionTests() => DependencyInjection.ConfigureValidation();

    private static (VndrTypeService Service, StubRepository<VndrType> Repository, StubUnitOfWork<VndrType> UnitOfWork) VendorTypes()
    {
        var repository = new StubRepository<VndrType> { KeyGenerated = false, Existing = new VndrType { VndrTypeCd = "VT", VndrTypeDesc = "Parts" } };
        var unitOfWork = new StubUnitOfWork<VndrType>(repository);
        var service = new VndrTypeService(
            unitOfWork, new StubReadRepository<VndrType>(), new CreateVndrTypeRequestValidator(), new UpdateVndrTypeRequestValidator());
        return (service, repository, unitOfWork);
    }

    private static (WhseBinService Service, StubUnitOfWork<WhseBin> UnitOfWork) WarehouseBins()
    {
        var repository = new StubRepository<WhseBin> { KeyGenerated = false, Existing = new WhseBin { WhseId = 1, Rack = "A", Upright = 3, Shelf = "B" } };
        var unitOfWork = new StubUnitOfWork<WhseBin>(repository);
        var service = new WhseBinService(
            unitOfWork, new StubReadRepository<WhseBin>(), new CreateWhseBinRequestValidator(), new UpdateWhseBinRequestValidator(), new FakeWarehouseQueries());
        return (service, unitOfWork);
    }

    [Fact]
    public async Task Vendor_type_update_of_a_changed_row_is_a_concurrency_conflict()
    {
        var (service, _, unitOfWork) = VendorTypes();
        unitOfWork.SaveException = new ConcurrencyConflictException("changed");

        var result = await service.UpdateAsync(["VT"], new UpdateVndrTypeRequest { VndrTypeDesc = "Tools", RowVersion = Version });

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal("The record was changed by another user. Reload it and try again.", result.Error.Message);
    }

    [Fact]
    public async Task Vendor_type_update_with_an_empty_row_version_is_rejected()
    {
        var (service, _, unitOfWork) = VendorTypes();

        var result = await service.UpdateAsync(["VT"], new UpdateVndrTypeRequest { VndrTypeDesc = "Tools", RowVersion = [] });

        Assert.Equal("record.row_version_required", result.Error.Code);
        Assert.Equal(0, unitOfWork.Saves);
    }

    [Fact]
    public async Task Vendor_type_delete_needs_the_row_version_and_then_deactivates()
    {
        var (service, repository, unitOfWork) = VendorTypes();

        var missing = await service.DeleteAsync(["VT"], null);
        Assert.Equal("record.row_version_required", missing.Error.Code);
        Assert.Equal(0, unitOfWork.Saves);

        var deleted = await service.DeleteAsync(["VT"], Version);
        Assert.True(deleted.IsSuccess);
        Assert.Equal("N", repository.Existing!.ActiveInd);
        Assert.Equal(1, unitOfWork.Saves);
    }

    [Fact]
    public async Task Vendor_type_delete_of_a_changed_row_is_a_concurrency_conflict()
    {
        var (service, _, unitOfWork) = VendorTypes();
        unitOfWork.SaveException = new ConcurrencyConflictException("changed");

        var result = await service.DeleteAsync(["VT"], Version);

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
    }

    [Fact]
    public async Task Warehouse_bin_update_of_a_changed_row_is_a_concurrency_conflict()
    {
        var (service, unitOfWork) = WarehouseBins();
        unitOfWork.SaveException = new ConcurrencyConflictException("changed");

        var result = await service.UpdateAsync([1, "A", (byte)3, "B"], new UpdateWhseBinRequest { Comments = "x", RowVersion = Version });

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
    }

    [Fact]
    public async Task Warehouse_bin_update_with_a_row_version_saves()
    {
        var (service, unitOfWork) = WarehouseBins();

        var result = await service.UpdateAsync([1, "A", (byte)3, "B"], new UpdateWhseBinRequest { Comments = "x", ActiveInd = "N", RowVersion = Version });

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
        Assert.Equal(1, unitOfWork.Saves);
    }
}
