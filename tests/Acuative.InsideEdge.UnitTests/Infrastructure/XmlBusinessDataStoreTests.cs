using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.Infrastructure.BusinessData;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
namespace Acuative.InsideEdge.UnitTests.Infrastructure;

public sealed class XmlBusinessDataStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "insideedge-bd-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private XmlBusinessDataStore Create() =>
        new(Options.Create(new BusinessDataOptions { FilePath = "data/BusinessData.xml" }), new FakeEnvironment(_directory));

    private string FilePath => Path.Combine(_directory, "data", "BusinessData.xml");

    [Fact]
    public async Task A_missing_file_is_seeded_from_the_legacy_data()
    {
        var roots = await Create().ReadAllAsync();
        Assert.Equal(77, roots.Count);
        Assert.Equal("RESOLUTION", roots[0].Name);
        Assert.Equal(4, roots.Single(r => r.Name == "CLNINVFREQ").Rows.Count);
        Assert.Equal(6, roots.Single(r => r.Name == "EMP_SKILL_PROFICIENCY").Rows.Count);
        Assert.True(File.Exists(FilePath));
        Assert.Equal("Resolution", roots[0].Rows[0].DisplayMember);
        Assert.Equal("R", roots[0].Rows[0].ValueMember);
        Assert.Equal("1", roots[0].Rows[0].SequenceNumber);
    }

    [Fact]
    public async Task Rows_without_a_comment_are_read_as_empty()
    {
        var years = (await Create().ReadAllAsync()).Single(r => r.Name == "YEAR");
        Assert.Contains(years.Rows, row => row.DisplayMember == "2012" && row.Comment == string.Empty);
    }

    [Fact]
    public async Task Replacing_a_root_keeps_its_position_and_matches_the_name_case_insensitively()
    {
        var store = Create();
        var before = (await store.ReadAllAsync()).Select(r => r.Name).ToList();
        await store.ReplaceRootAsync("resolution", [new("9", "Only", "O", "c")]);
        var after = await store.ReadAllAsync();
        Assert.Equal(before, after.Select(r => r.Name));
        Assert.Equal([new BusinessDataRowDto("9", "Only", "O", "c")], after[0].Rows);
    }

    [Fact]
    public async Task A_new_root_is_appended_and_survives_a_round_trip()
    {
        await Create().ReplaceRootAsync("BRAND_NEW", [new("1", "One", "1", string.Empty), new("2", "Two", "2", "x")]);
        var roots = await Create().ReadAllAsync();
        Assert.Equal("BRAND_NEW", roots[^1].Name);
        Assert.Equal(2, roots[^1].Rows.Count);
        Assert.Equal("x", roots[^1].Rows[1].Comment);
    }

    [Fact]
    public async Task An_empty_row_list_removes_the_root_or_stores_nothing()
    {
        var store = Create();
        await store.ReplaceRootAsync("CLNINVFREQ", []);
        await store.ReplaceRootAsync("NEVER_SAVED", []);
        var names = (await store.ReadAllAsync()).Select(r => r.Name).ToList();
        Assert.DoesNotContain("CLNINVFREQ", names);
        Assert.DoesNotContain("NEVER_SAVED", names);
        Assert.Equal(76, names.Count);
    }

    private sealed class FakeEnvironment(string contentRoot) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";

        public string ApplicationName { get; set; } = "Tests";

        public string ContentRootPath { get; set; } = contentRoot;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
