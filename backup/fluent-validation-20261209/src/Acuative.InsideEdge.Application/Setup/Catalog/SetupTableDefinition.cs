namespace Acuative.InsideEdge.Application.Setup.Catalog;

/// <summary>One setup table of the legacy generic maintenance form, as exposed under /api/{Route}.</summary>
/// <param name="Route">API route below /api, for example "countries" or "automated-reports/code-off".</param>
/// <param name="Title">Display name (legacy display_menu_name).</param>
/// <param name="MenuName">Legacy menu_name; the permission key checked for every request.</param>
/// <param name="CanUpdate">False when the table has no PUT (all columns are keys).</param>
public sealed record SetupTableDefinition(
    string Route,
    string Title,
    string MenuName,
    Type EntityType,
    Type DtoType,
    Type CreateRequestType,
    Type UpdateRequestType,
    bool CanUpdate,
    SetupDeleteMode DeleteMode);
