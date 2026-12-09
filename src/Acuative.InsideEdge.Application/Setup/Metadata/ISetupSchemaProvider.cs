using Acuative.InsideEdge.Application.Setup.Catalog;

namespace Acuative.InsideEdge.Application.Setup.Metadata;

/// <summary>Builds the field schema of a setup table from the persistence model (no user-specific data).</summary>
public interface ISetupSchemaProvider
{
    SetupTableSchema GetSchema(SetupTableDefinition table);
}
