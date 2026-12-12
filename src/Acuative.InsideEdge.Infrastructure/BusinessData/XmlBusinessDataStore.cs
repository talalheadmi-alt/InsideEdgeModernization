using System.Reflection;
using System.Xml.Linq;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Acuative.InsideEdge.Application.Setup.Administration.Contracts;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
namespace Acuative.InsideEdge.Infrastructure.BusinessData;

/// <summary>
/// The business data in the legacy XML shape: &lt;BUSINESSDATA&gt;&lt;ROOT&gt;&lt;DISPLAY_MEMBER/&gt;&lt;VALUE_MEMBER/&gt;
/// &lt;SEQ_NUM/&gt;&lt;COMMENT/&gt;&lt;/ROOT&gt;...&lt;/BUSINESSDATA&gt; where every row is an element named after its root.
/// A missing file is seeded from an embedded copy of the legacy BusinessData.xml. Writes are atomic and serialized.
/// </summary>
public sealed class XmlBusinessDataStore(IOptions<BusinessDataOptions> options, IHostEnvironment environment) : IBusinessDataStore
{
    private const string RootElement = "BUSINESSDATA";
    private const string SeedResource = "BusinessData.seed.xml";
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private string FilePath => Path.IsPathRooted(options.Value.FilePath)
        ? options.Value.FilePath
        : Path.Combine(environment.ContentRootPath, options.Value.FilePath);

    public async Task<IReadOnlyList<BusinessDataRootDetailDto>> ReadAllAsync(CancellationToken ct = default)
    {
        await Gate.WaitAsync(ct);
        try
        {
            return Group(await LoadAsync(ct));
        }
        finally
        {
            Gate.Release();
        }
    }

    public async Task ReplaceRootAsync(string name, IReadOnlyList<BusinessDataRowDto> rows, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(rows);
        await Gate.WaitAsync(ct);
        try
        {
            var roots = Group(await LoadAsync(ct)).ToList();
            var index = roots.FindIndex(root => string.Equals(root.Name, name, StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                if (rows.Count == 0)
                {
                    roots.RemoveAt(index);
                }
                else
                {
                    roots[index] = new BusinessDataRootDetailDto(roots[index].Name, rows);
                }
            }
            else if (rows.Count > 0)
            {
                roots.Add(new BusinessDataRootDetailDto(name, rows));
            }
            else
            {
                return;
            }

            var document = new XDocument(new XElement(
                RootElement,
                roots.SelectMany(root => root.Rows.Select(row => new XElement(
                    root.Name,
                    new XElement("DISPLAY_MEMBER", row.DisplayMember),
                    new XElement("VALUE_MEMBER", row.ValueMember),
                    new XElement("SEQ_NUM", row.SequenceNumber),
                    new XElement("COMMENT", row.Comment))))));
            await WriteAsync(document, ct);
        }
        finally
        {
            Gate.Release();
        }
    }

    private async Task<XDocument> LoadAsync(CancellationToken ct)
    {
        var path = FilePath;
        if (!File.Exists(path))
        {
            await using var seed = Assembly.GetExecutingAssembly().GetManifestResourceStream(SeedResource)
                ?? throw new InvalidOperationException($"Embedded resource {SeedResource} is missing.");
            var document = await XDocument.LoadAsync(seed, LoadOptions.None, ct);
            await WriteAsync(document, ct);
            return document;
        }

        await using var stream = File.OpenRead(path);
        return await XDocument.LoadAsync(stream, LoadOptions.None, ct);
    }

    private async Task WriteAsync(XDocument document, CancellationToken ct)
    {
        var path = FilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = File.Create(temporary))
            {
                await document.SaveAsync(stream, SaveOptions.None, ct);
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    private static List<BusinessDataRootDetailDto> Group(XDocument document)
    {
        var names = new List<string>();
        var rows = new Dictionary<string, List<BusinessDataRowDto>>(StringComparer.OrdinalIgnoreCase);
        foreach (var element in document.Root?.Elements() ?? [])
        {
            var name = element.Name.LocalName;
            if (!rows.TryGetValue(name, out var list))
            {
                list = [];
                rows[name] = list;
                names.Add(name);
            }

            list.Add(new BusinessDataRowDto(
                Text(element, "SEQ_NUM"),
                Text(element, "DISPLAY_MEMBER"),
                Text(element, "VALUE_MEMBER"),
                Text(element, "COMMENT")));
        }

        return names.Select(name => new BusinessDataRootDetailDto(name, rows[name])).ToList();
    }

    private static string Text(XElement row, string column) => row.Element(column)?.Value ?? string.Empty;
}
