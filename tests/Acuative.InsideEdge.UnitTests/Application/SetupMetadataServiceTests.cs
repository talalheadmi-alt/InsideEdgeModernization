using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Metadata;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

public sealed class SetupMetadataServiceTests
{
    [Theory]
    [InlineData("countries", PermissionLevel.Update, true, true, false)]
    [InlineData("automated-reports/code-off", PermissionLevel.Update, true, true, true)]
    [InlineData("automated-reports/code-off", PermissionLevel.View, false, false, false)]
    [InlineData("countries", PermissionLevel.View, false, false, false)]
    [InlineData("holidays", PermissionLevel.Update, true, true, false)]
    [InlineData("ship-via", PermissionLevel.Update, true, false, false)]
    public async Task Actions_follow_the_permission_and_the_table(string route, PermissionLevel level, bool create, bool edit, bool delete)
    {
        var service = new SetupMetadataService(new FakeSchemas(), new FakePermissions(level), new FakeUser(7));

        var result = await service.GetSchemaAsync(route);

        Assert.True(result.IsSuccess);
        Assert.Equal(level, result.Value.Permission);
        Assert.Equal(create, result.Value.CanCreate);
        Assert.Equal(edit, result.Value.CanEdit);
        Assert.Equal(delete, result.Value.CanDelete);
    }

    [Fact]
    public async Task No_permission_is_forbidden()
    {
        var service = new SetupMetadataService(new FakeSchemas(), new FakePermissions(PermissionLevel.None), new FakeUser(7));
        var result = await service.GetSchemaAsync("countries");
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    [Fact]
    public async Task Unknown_table_is_not_found()
    {
        var service = new SetupMetadataService(new FakeSchemas(), new FakePermissions(PermissionLevel.Update), new FakeUser(7));
        var result = await service.GetSchemaAsync("nope");
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Permission_is_checked_against_the_legacy_menu_name()
    {
        var permissions = new FakePermissions(PermissionLevel.View);
        var service = new SetupMetadataService(new FakeSchemas(), permissions, new FakeUser(7));

        await service.GetSchemaAsync("automated-reports/code-off");

        Assert.Equal((7, LegacyMenus.CcRptCodeOff), permissions.LastCheck);
    }

    private sealed class FakeSchemas : ISetupSchemaProvider
    {
        public SetupTableSchema GetSchema(SetupTableDefinition table) =>
            new(table.Route, table.Title, PermissionLevel.None, false, false, false, table.DeleteMode, true, ["id"], "id", []);
    }

    private sealed class FakePermissions(PermissionLevel level) : IPermissionService
    {
        public (int, string)? LastCheck { get; private set; }

        public Task<UserPermissions> GetAsync(int employeeId, CancellationToken ct = default) => Task.FromResult(UserPermissions.Empty);

        public Task<PermissionLevel> GetFormLevelAsync(int employeeId, string menuName, CancellationToken ct = default)
        {
            LastCheck = (employeeId, menuName);
            return Task.FromResult(level);
        }

        public Task<PermissionLevel> GetOperationLevelAsync(int employeeId, string menuName, string operationName, CancellationToken ct = default) =>
            Task.FromResult(level);
    }

    private sealed class FakeUser(int? employeeId) : ICurrentUser
    {
        public int? EmployeeId => employeeId;
        public AuthenticationMode? AuthenticationMode => Acuative.InsideEdge.Domain.Identity.AuthenticationMode.InsidEdge;
        public string? IpAddress => "127.0.0.1";
    }
}
