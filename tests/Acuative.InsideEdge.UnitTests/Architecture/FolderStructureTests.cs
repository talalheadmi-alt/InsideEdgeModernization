using System.Text.RegularExpressions;

namespace Acuative.InsideEdge.UnitTests.Architecture;

/// <summary>
/// Guards the backend layout (see "Backend layout" in AGENTS.md): namespaces follow folders, setup code is grouped by
/// business module with the same module names in every layer, and inside a module each file sits in the folder of its kind.
/// </summary>
public sealed class FolderStructureTests
{
    private static readonly HashSet<string> ExcludedDirs = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "logs", "Migrations" };

    // Application\Setup folders that hold the setup framework, not a business module.
    private static readonly HashSet<string> SetupFrameworkFolders = new(StringComparer.Ordinal) { "Catalog", "Lookups", "Metadata", "Shared" };

    private static readonly Regex NamespaceRegex = new(@"^namespace\s+([\w.]+)", RegexOptions.Multiline | RegexOptions.Compiled);

    private static readonly string Src = Path.Combine(FindRepoRoot(), "src");

    [Fact]
    public void Namespaces_follow_folders()
    {
        var wrong = new List<string>();
        foreach (var file in EnumerateSourceFiles(Src))
        {
            var match = NamespaceRegex.Match(File.ReadAllText(file));
            if (!match.Success)
            {
                continue; // top-level statements (Program.cs)
            }

            var expected = Path.GetRelativePath(Src, Path.GetDirectoryName(file)!).Replace(Path.DirectorySeparatorChar, '.');
            if (match.Groups[1].Value != expected)
            {
                wrong.Add($"{Relative(file)}: namespace {match.Groups[1].Value}, expected {expected}");
            }
        }

        Assert.True(wrong.Count == 0, "Namespaces that do not follow their folder:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Setup_modules_have_the_same_names_in_every_layer()
    {
        var modules = ApplicationModules().Select(Path.GetFileName).ToHashSet(StringComparer.Ordinal);
        Assert.NotEmpty(modules);

        var unknown = new[]
            {
                Path.Combine(Src, "Acuative.InsideEdge.Domain", "Setup"),
                Path.Combine(Src, "Acuative.InsideEdge.Infrastructure", "Persistence", "Setup"),
                Path.Combine(Src, "Acuative.InsideEdge.WebApi", "Endpoints", "Setup"),
            }
            .SelectMany(Directory.GetDirectories)
            .Where(dir => !modules.Contains(Path.GetFileName(dir)))
            .Select(Relative)
            .ToList();

        Assert.True(unknown.Count == 0, "Setup module folders with no Application\\Setup module of the same name:" + Environment.NewLine + string.Join(Environment.NewLine, unknown));
    }

    [Fact]
    public void Application_module_files_are_in_the_folder_of_their_kind()
    {
        var areas = ApplicationModules()
            .Append(Path.Combine(Src, "Acuative.InsideEdge.Application", "ScrollingReports"))
            .Append(Path.Combine(Src, "Acuative.InsideEdge.Application", "Utilities"))
            .Append(Path.Combine(Src, "Acuative.InsideEdge.Application", "Dashboard"))
            .Append(Path.Combine(Src, "Acuative.InsideEdge.Application", "Invoicing"));

        var wrong = Misplaced(areas, ApplicationKind);

        Assert.True(wrong.Count == 0, "Application files outside the folder of their kind:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Infrastructure_module_files_are_in_the_folder_of_their_kind()
    {
        var persistence = Path.Combine(Src, "Acuative.InsideEdge.Infrastructure", "Persistence");
        var areas = Directory.GetDirectories(Path.Combine(persistence, "Setup"))
            .Append(Path.Combine(persistence, "ScrollingReports"))
            .Append(Path.Combine(persistence, "Utilities"))
            .Append(Path.Combine(persistence, "Dashboard"))
            .Append(Path.Combine(persistence, "Invoicing"));

        var wrong = Misplaced(areas, InfrastructureKind);

        Assert.True(wrong.Count == 0, "Infrastructure files outside the folder of their kind:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Screen_queries_and_stores_live_in_their_module_not_in_the_shared_persistence_interfaces()
    {
        var shared = Path.Combine(Src, "Acuative.InsideEdge.Application", "Interfaces", "Persistence");
        var screenPorts = Directory.GetFiles(shared, "*.cs")
            .Where(f => Regex.IsMatch(Path.GetFileNameWithoutExtension(f), @"^I\w+(Queries|Store)$"))
            .Select(Relative)
            .ToList();

        Assert.True(screenPorts.Count == 0, "Move these to Application\\<Area>\\<Module>\\Persistence:" + Environment.NewLine + string.Join(Environment.NewLine, screenPorts));
    }

    /// <summary>The folder (relative to the module) a file belongs in; "" for the module root.</summary>
    private static string ApplicationKind(string name) => name switch
    {
        _ when name.EndsWith("ScreenRegistration", StringComparison.Ordinal) || name.EndsWith("Options", StringComparison.Ordinal) => "",
        _ when Regex.IsMatch(name, "(Dto|Request|Contracts)$") => "Contracts",
        _ when name.EndsWith("Validators", StringComparison.Ordinal) => "Validators",
        _ when Regex.IsMatch(name, @"^I[A-Z]\w*(Queries|Store|Repository)$") => "Persistence",
        _ => "Services",
    };

    private static string InfrastructureKind(string name) => name switch
    {
        _ when name.EndsWith("PersistenceRegistration", StringComparison.Ordinal) => "",
        _ when Regex.IsMatch(name, "Configurations?$") => "Configurations",
        _ when name.EndsWith("Repository", StringComparison.Ordinal) => "Repositories",
        _ => "Queries",
    };

    private static List<string> Misplaced(IEnumerable<string> moduleDirs, Func<string, string> kindOf)
    {
        var wrong = new List<string>();
        foreach (var module in moduleDirs)
        {
            foreach (var file in EnumerateSourceFiles(module))
            {
                var folder = Path.GetRelativePath(module, Path.GetDirectoryName(file)!);
                var expected = kindOf(Path.GetFileNameWithoutExtension(file));
                if (folder != (expected.Length == 0 ? "." : expected))
                {
                    wrong.Add($"{Relative(file)} (expected {(expected.Length == 0 ? "the module root" : expected)})");
                }
            }
        }

        return wrong;
    }

    private static IEnumerable<string> ApplicationModules() =>
        Directory.GetDirectories(Path.Combine(Src, "Acuative.InsideEdge.Application", "Setup"))
            .Where(dir => !SetupFrameworkFolders.Contains(Path.GetFileName(dir)));

    private static IEnumerable<string> EnumerateSourceFiles(string root) =>
        Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(root, f)
                .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(ExcludedDirs.Contains));

    private static string Relative(string path) => Path.GetRelativePath(Src, path);

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "src")) &&
                dir.GetFiles("*.slnx").Length + dir.GetFiles("*.sln").Length > 0)
                return dir.FullName;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Repository root (folder with src and a solution file) not found.");
    }
}
