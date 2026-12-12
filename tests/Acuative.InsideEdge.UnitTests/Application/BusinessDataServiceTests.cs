using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Services;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>Legacy XmlMaintenance: roots in file order, row checks of the saved root only, empty root removed.</summary>
public sealed class BusinessDataServiceTests
{
    private readonly FakeStore _store = new();

    private BusinessDataService Create() => new(_store);

    private static BusinessDataRowDto Row(string display = "A", string value = "a", string sequence = "", string comment = "") =>
        new(sequence, display, value, comment);

    [Fact]
    public async Task Roots_are_listed_in_file_order_with_their_row_counts()
    {
        var roots = await Create().GetRootsAsync();
        Assert.Equal(["ZED", "ALPHA"], roots.Select(r => r.Name));
        Assert.Equal([2, 1], roots.Select(r => r.RowCount));
    }

    [Fact]
    public async Task An_unknown_root_is_not_found_and_a_known_one_is_found_case_insensitively()
    {
        Assert.True((await Create().GetRootAsync("missing")).IsFailure);
        var found = await Create().GetRootAsync(" alpha ");
        Assert.True(found.IsSuccess);
        Assert.Equal("ALPHA", found.Value.Name);
    }

    [Fact]
    public async Task Empty_display_and_value_use_the_legacy_text_and_the_zero_based_row_index()
    {
        var result = await Create().SaveRootAsync("ALPHA", new SaveBusinessDataRootRequest { Rows = [Row(), Row(display: " "), Row(value: "")] });
        Assert.True(result.IsFailure);
        var errors = result.Error.ValidationErrors!;
        Assert.Equal("Please Enter Display Member in row 1", errors["rows[1].displayMember"][0]);
        Assert.Equal("Please Enter Value Member in row 2", errors["rows[2].valueMember"][0]);
        Assert.False(errors.ContainsKey("rows[0].displayMember"));
        Assert.Equal(0, _store.Replaced);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1ABC")]
    [InlineData("A B")]
    public async Task A_name_that_is_not_an_xml_element_name_is_rejected(string name)
    {
        var result = await Create().SaveRootAsync(name, new SaveBusinessDataRootRequest { Rows = [Row()] });
        Assert.True(result.IsFailure);
        Assert.True(result.Error.ValidationErrors!.ContainsKey("name"));
    }

    [Fact]
    public async Task Sequence_and_comment_are_not_validated_and_values_are_stored_as_sent()
    {
        var result = await Create().SaveRootAsync(" NEW_ROOT ", new SaveBusinessDataRootRequest { Rows = [Row(" x ", " y ", "not a number", "c")] });
        Assert.True(result.IsSuccess);
        Assert.Equal("NEW_ROOT", _store.LastName);
        Assert.Equal(" x ", _store.Roots.Last().Rows[0].DisplayMember);
        Assert.Equal("not a number", _store.Roots.Last().Rows[0].SequenceNumber);
    }

    [Fact]
    public async Task Saving_no_rows_removes_the_root_and_returns_an_empty_detail()
    {
        var result = await Create().SaveRootAsync("ALPHA", new SaveBusinessDataRootRequest { Rows = [] });
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Rows);
        Assert.DoesNotContain(_store.Roots, r => r.Name == "ALPHA");
    }

    [Fact]
    public async Task Saving_no_rows_for_an_unknown_root_succeeds_without_adding_it()
    {
        var result = await Create().SaveRootAsync("NOTHING", new SaveBusinessDataRootRequest());
        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(_store.Roots, r => r.Name == "NOTHING");
    }

    private sealed class FakeStore : IBusinessDataStore
    {
        public List<BusinessDataRootDetailDto> Roots { get; } =
        [
            new("ZED", [Row(), Row("B", "b")]),
            new("ALPHA", [Row()])
        ];

        public int Replaced { get; private set; }

        public string? LastName { get; private set; }

        public Task<IReadOnlyList<BusinessDataRootDetailDto>> ReadAllAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<BusinessDataRootDetailDto>>(Roots.ToList());

        public Task ReplaceRootAsync(string name, IReadOnlyList<BusinessDataRowDto> rows, CancellationToken ct = default)
        {
            Replaced++;
            LastName = name;
            var index = Roots.FindIndex(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));
            if (rows.Count == 0)
            {
                if (index >= 0)
                {
                    Roots.RemoveAt(index);
                }
            }
            else if (index >= 0)
            {
                Roots[index] = new BusinessDataRootDetailDto(Roots[index].Name, rows);
            }
            else
            {
                Roots.Add(new BusinessDataRootDetailDto(name, rows));
            }

            return Task.CompletedTask;
        }
    }
}
