using System.Xml.Linq;

namespace DesktopKit.Architecture.Tests;

/// <summary>
/// The dependency rule, read from the project files. A project's layer is the last part of its name, for DesktopKit (kit/)
/// and for the app (src/) alike, so a new project or a new app is covered without adding it here.
/// </summary>
public sealed class LayeringTests
{
    /// <summary>The layers, and those each may reference, in DesktopKit or in the app. Every layer may also reference its own in DesktopKit.</summary>
    private static readonly Dictionary<string, string[]> Layers = new()
    {
        ["Core"] = [],
        ["Windows"] = ["Core"],
        ["Presentation"] = ["Core"],
        ["UI"] = [],
        ["App"] = ["Core", "Windows", "Presentation", "UI"],
    };

    /// <summary>Layers that run anywhere, and so can be tested anywhere and reused under another user interface.</summary>
    private static readonly string[] PortableLayers = ["Core", "Presentation"];

    private static readonly string Root = FindRoot();

    public static TheoryData<string> Projects { get; } =
        [.. new[] { "kit", "src" }.SelectMany(folder => Directory.GetFiles(Path.Combine(Root, folder), "*.csproj", SearchOption.AllDirectories))
            .Select(path => Path.GetRelativePath(Root, path))];

    [Theory]
    [MemberData(nameof(Projects))]
    public void A_project_references_only_the_layers_it_may(string path)
    {
        var project = new Project(path);
        Assert.Contains(project.Layer, Layers.Keys);

        Assert.All(project.ProjectReferences, reference =>
        {
            Assert.True(reference.IsKit || !project.IsKit, $"DesktopKit knows no app, but {project.Name} references {reference.Name}.");
            string[] allowed = project.IsKit ? Layers[project.Layer] : [project.Layer, .. Layers[project.Layer]];
            Assert.Contains(reference.Layer, allowed);
        });
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void Portable_layers_know_neither_windows_nor_a_ui_framework(string path)
    {
        var project = new Project(path);
        if (!PortableLayers.Contains(project.Layer))
        {
            return;
        }

        Assert.DoesNotContain("-windows", project.Value("TargetFramework"), StringComparison.Ordinal);
        Assert.Null(project.Value("UseWPF"));
        Assert.Null(project.Value("UseWindowsForms"));
        Assert.Null(project.Value("UseWinUI"));
        Assert.DoesNotContain(project.Xml.Descendants("Import"), import =>
            import.Attribute("Project")!.Value.EndsWith("WinUI.props", StringComparison.Ordinal));
        Assert.Empty(project.Xml.Descendants("FrameworkReference"));
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void Core_needs_no_implementation_from_a_package(string path)
    {
        var project = new Project(path);
        if (project.Layer == "Core")
        {
            Assert.All(project.Xml.Descendants("PackageReference"), package =>
                Assert.EndsWith(".Abstractions", package.Attribute("Include")!.Value, StringComparison.Ordinal));
        }
    }

    /// <summary>The repository's root: the folder with the solution.</summary>
    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (directory.EnumerateFiles("*.slnx").Any())
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("No solution was found above the test output folder.");
    }

    private sealed class Project(string path)
    {
        public string Name { get; } = Path.GetFileNameWithoutExtension(path.Replace('\\', '/'));

        public string Layer => Name.Split('.')[^1];

        public bool IsKit => Name.StartsWith("DesktopKit.", StringComparison.Ordinal);

        public XDocument Xml => field ??= XDocument.Load(Path.Combine(Root, path));

        public IEnumerable<Project> ProjectReferences =>
            Xml.Descendants("ProjectReference").Select(reference => new Project(reference.Attribute("Include")!.Value));

        public string? Value(string property) => Xml.Descendants(property).SingleOrDefault()?.Value;
    }
}
