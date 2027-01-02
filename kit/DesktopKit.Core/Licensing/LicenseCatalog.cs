using System.Reflection;

namespace DesktopKit.Core.Licensing;

/// <summary>
/// The licenses the build wrote into the program (kit/Licenses.targets, which describes the format). Nothing is read until it is
/// asked for, nor kept, as hardly anyone looks at it.
/// </summary>
/// <param name="open">Opens something the build embedded, by its name; <see langword="null"/> when there is no such thing.</param>
public sealed class LicenseCatalog(Func<string, Stream?> open)
{
    private const string Folder = "licenses/";

    public static LicenseCatalog FromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        return new LicenseCatalog(assembly.GetManifestResourceStream);
    }

    /// <summary>The program first, then everything inside it.</summary>
    public IReadOnlyList<LicensedComponent> ReadComponents() =>
        [.. Read("index.tsv").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Parse)];

    /// <summary>The license of a component and its notices, one after the other; empty when it came without.</summary>
    public string ReadText(LicensedComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);
        return string.Join($"\n\n{new string('─', 40)}\n\n", component.Texts.Select(Read));
    }

    private static LicensedComponent Parse(string line)
    {
        // A line that ends in empty fields has lost its last tabs to trimming.
        var fields = line.Split('\t');
        string Field(int index) => fields.ElementAtOrDefault(index) ?? string.Empty;
        return new LicensedComponent(
            Field(0),
            Field(1),
            Field(2) is { Length: > 0 } license ? license : null,
            Field(3),
            Uri.TryCreate(Field(4), UriKind.Absolute, out var website) ? website : null,
            Uri.TryCreate(Field(5), UriKind.Absolute, out var licensePage) ? licensePage : null,
            Field(6).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private string Read(string name)
    {
        using var stream = open(Folder + name) ?? throw new InvalidOperationException($"The build did not embed {Folder}{name}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n").Trim('\n');
    }
}
