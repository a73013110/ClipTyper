using System.Reflection;

namespace DesktopKit.Core;

/// <summary>
/// What the app says about itself. The build writes all of it into the program (AppIdentity.props, and the version from the
/// release's git tag), so it is read from there and kept nowhere else.
/// </summary>
/// <param name="Name">Also names what the app leaves in Windows: its folders, its entry at sign-in and its hidden window.</param>
/// <param name="Description">One sentence on what the app does.</param>
/// <param name="Version">Such as 1.2.3 or 1.2.3-beta.1; 0.0.0-dev in a build that is no release.</param>
/// <param name="Commit">The git commit the program was built from, if known.</param>
/// <param name="License">The license's SPDX identifier, such as Apache-2.0.</param>
/// <param name="Repository">The project's page on GitHub.</param>
public sealed record AppInfo(
    string Name, string Description, string Version, string? Commit, string Copyright, string License, Uri Repository)
{
    /// <summary>The license's full text, on GitHub.</summary>
    public Uri LicensePage => PageOf("LICENSE");

    /// <summary>The licenses of the components the program contains, on GitHub.</summary>
    public Uri ThirdPartyNoticesPage => PageOf("THIRD-PARTY-NOTICES.txt");

    /// <summary>Reads what the build wrote into an assembly. Throws when something is missing there.</summary>
    public static AppInfo FromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var (version, commit) = ParseVersion(Read<AssemblyInformationalVersionAttribute>(assembly).InformationalVersion);
        var metadata = assembly.GetCustomAttributes<AssemblyMetadataAttribute>().ToLookup(item => item.Key, item => item.Value!);
        return new AppInfo(
            Read<AssemblyProductAttribute>(assembly).Product,
            Read<AssemblyDescriptionAttribute>(assembly).Description,
            version,
            commit,
            Read<AssemblyCopyrightAttribute>(assembly).Copyright,
            metadata["License"].Single(),
            new Uri(metadata["RepositoryUrl"].Single()));
    }

    /// <summary>Splits "1.2.3+commit", which is how the .NET SDK stamps a build from a git checkout.</summary>
    internal static (string Version, string? Commit) ParseVersion(string informationalVersion)
    {
        var parts = informationalVersion.Split('+', 2);
        return (parts[0], parts.ElementAtOrDefault(1));
    }

    private Uri PageOf(string file) => new($"{Repository}/blob/HEAD/{file}");

    private static T Read<T>(Assembly assembly)
        where T : Attribute =>
        assembly.GetCustomAttribute<T>() ?? throw new InvalidOperationException($"{assembly.GetName().Name} has no {typeof(T).Name}.");
}
