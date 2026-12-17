using System.Reflection;
using System.Xml.Linq;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Services;

namespace ClipTyper.Architecture.Tests;

/// <summary>
/// The dependency rule, checked two ways: by the project files (every layer) and by the compiled assemblies of the
/// layers that must run anywhere (Core and Presentation).
/// </summary>
public sealed class LayeringTests
{
    /// <summary>Every project in src and the projects it may reference. Anything not listed here is a violation.</summary>
    private static readonly Dictionary<string, string[]> Layers = new()
    {
        ["ClipTyper.Core"] = [],
        ["ClipTyper.Windows"] = ["ClipTyper.Core"],
        ["ClipTyper.Presentation"] = ["ClipTyper.Core"],
        ["ClipTyper.UI"] = [],
        ["ClipTyper.App"] = ["ClipTyper.Core", "ClipTyper.Windows", "ClipTyper.Presentation", "ClipTyper.UI"],
    };

    public static TheoryData<string, string[]> AllowedReferences =>
        new(Layers.Select(layer => (layer.Key, layer.Value)));

    private static readonly string[] UiFrameworkAssemblies = ["PresentationCore", "PresentationFramework", "WindowsBase", "System.Windows.Forms"];

    [Theory]
    [MemberData(nameof(AllowedReferences))]
    public void Projects_reference_only_the_layers_they_may(string project, string[] allowed)
    {
        var references = ProjectReferences(project);

        Assert.All(references, reference => Assert.Contains(reference, allowed));
    }

    [Fact]
    public void Every_project_in_src_has_a_layering_rule()
    {
        var projects = Directory.GetDirectories(Path.Combine(RepoRoot, "src")).Select(Path.GetFileName).Order();

        Assert.Equal(Layers.Keys.Order(), projects);
    }

    [Theory]
    [InlineData("ClipTyper.Core")]
    [InlineData("ClipTyper.Presentation")]
    public void Portable_layers_target_plain_net(string project)
    {
        var targetFramework = LoadProject(project).Descendants("TargetFramework").Single().Value;

        Assert.DoesNotContain("-windows", targetFramework, StringComparison.Ordinal);
    }

    [Fact]
    public void Core_uses_no_other_layer_and_no_ui_framework() =>
        AssertReferencesNone(typeof(TypingCoordinator).Assembly, ["ClipTyper.", .. UiFrameworkAssemblies, "CommunityToolkit"]);

    [Fact]
    public void Presentation_uses_only_core_and_no_ui_framework()
    {
        var assembly = typeof(TypingService).Assembly;

        AssertReferencesNone(assembly, UiFrameworkAssemblies);
        Assert.All(
            assembly.GetReferencedAssemblies().Where(name => name.Name!.StartsWith("ClipTyper.", StringComparison.Ordinal)),
            name => Assert.Equal("ClipTyper.Core", name.Name));
    }

    private static void AssertReferencesNone(Assembly assembly, string[] forbiddenPrefixes) =>
        Assert.All(assembly.GetReferencedAssemblies(), name =>
            Assert.DoesNotContain(forbiddenPrefixes, prefix => name.Name!.StartsWith(prefix, StringComparison.Ordinal)));

    private static string[] ProjectReferences(string project) =>
        [.. LoadProject(project).Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension(reference.Attribute("Include")!.Value.Replace('\\', '/')))];

    private static XDocument LoadProject(string project) =>
        XDocument.Load(Path.Combine(RepoRoot, "src", project, project + ".csproj"));

    private static string RepoRoot { get; } = FindRepoRoot();

    private static string FindRepoRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ClipTyper.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("ClipTyper.slnx was not found above the test output folder.");
    }
}
