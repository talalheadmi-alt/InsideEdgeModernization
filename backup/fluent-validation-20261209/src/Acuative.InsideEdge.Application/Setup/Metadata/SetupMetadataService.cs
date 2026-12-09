using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Metadata;

public interface ISetupMetadataService
{
    Task<Result<SetupTableSchema>> GetSchemaAsync(string route, CancellationToken ct = default);
}

/// <summary>Returns a table's schema with the actions the signed-in user may take (legacy View/Update permission).</summary>
public sealed class SetupMetadataService(ISetupSchemaProvider schemas, IPermissionService permissions, ICurrentUser currentUser)
    : ISetupMetadataService
{
    public static readonly Error TableNotFound = Error.NotFound("setup.table_not_found", "The setup table was not found.");
    public static readonly Error NoAccess = Error.Forbidden("auth.forbidden", "You do not have access to this table.");

    public async Task<Result<SetupTableSchema>> GetSchemaAsync(string route, CancellationToken ct = default)
    {
        var table = SetupCatalog.FindByRoute(route);
        if (table is null)
        {
            return TableNotFound;
        }

        if (currentUser.EmployeeId is not { } employeeId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var level = await permissions.GetFormLevelAsync(employeeId, table.MenuName, ct);
        if (level == PermissionLevel.None)
        {
            return NoAccess;
        }

        var canChange = level == PermissionLevel.Update;
        return schemas.GetSchema(table) with
        {
            Permission = level,
            CanCreate = canChange,
            CanEdit = canChange && table.CanUpdate,
            CanDelete = canChange && table.DeleteMode != SetupDeleteMode.None
        };
    }
}
