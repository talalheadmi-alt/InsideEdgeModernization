using System.Text.Json.Serialization;
namespace Acuative.InsideEdge.Application.Setup.Administration.Contracts;

/// <summary>One root of the business data file (a legacy XmlMaintenance combo item) and its number of rows.</summary>
public sealed record BusinessDataRootDto(string Name, int RowCount);

/// <summary>One row of a root. All four legacy columns are strings and may be empty.</summary>
public sealed record BusinessDataRowDto(
    [property: JsonPropertyName("seqNum")] string SequenceNumber,
    string DisplayMember,
    string ValueMember,
    string Comment);

public sealed record BusinessDataRootDetailDto(string Name, IReadOnlyList<BusinessDataRowDto> Rows);

/// <summary>The complete row list of one root; an empty list removes the root (legacy GetXml omits empty tables).</summary>
public sealed class SaveBusinessDataRootRequest
{
    public IReadOnlyList<BusinessDataRowDto>? Rows { get; init; }
}
