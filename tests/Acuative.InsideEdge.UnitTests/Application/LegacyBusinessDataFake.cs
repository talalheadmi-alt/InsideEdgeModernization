using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>A business data store holding a few roots of the legacy BusinessData.xml (values as in the legacy file).</summary>
internal sealed class LegacyBusinessDataFake : IBusinessDataStore
{
    public List<BusinessDataRootDetailDto> Roots { get; } =
    [
        new("PRODIND",
        [
            Row("1", "C(Client Spares)", "C"),
            Row("2", "M(Client Spares Managed by Telsource)", "M"),
            Row("3", "N(None)", "N"),
            Row("4", "T(Telsource Spares)", "T")
        ]),
        new("SPAREIND",
        [
            Row("1", "Telsource Spares", "first"),
            Row("2", "Customer Spares", "second")
        ]),
        // SEQ_NUM order differs from the file order, and one row has no display member.
        new("CLNINVFREQ",
        [
            Row("3", "Daily(EveryDay)", "E"),
            Row("1", "Daily(Tuesday - Saturday)", "D"),
            Row("", "Monthly", "M"),
            Row("2", "Weekly", "W"),
            Row("5", " ", "X")
        ]),
        new("TERMYEAR", [Row("1", "1", "first"), Row("2", "2", "second"), Row("3", "20", "third")])
    ];

    public Task<IReadOnlyList<BusinessDataRootDetailDto>> ReadAllAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<BusinessDataRootDetailDto>>(Roots.ToList());

    public Task ReplaceRootAsync(string name, IReadOnlyList<BusinessDataRowDto> rows, CancellationToken ct = default) =>
        throw new NotSupportedException();

    private static BusinessDataRowDto Row(string seq, string display, string value) => new(seq, display, value, string.Empty);
}
