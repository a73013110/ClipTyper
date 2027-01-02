namespace DesktopKit.Core.Licensing;

/// <summary>A part of the program that someone holds the copyright of: the program itself, or a package inside it.</summary>
/// <param name="License">The license's SPDX identifier, such as MIT; <see langword="null"/> for a license of its own.</param>
/// <param name="LicensePage">Where the license is, when the component came without its text.</param>
/// <param name="Texts">The names of its texts in the <see cref="LicenseCatalog"/>: its license, then the notices of what it contains.</param>
public sealed record LicensedComponent(
    string Name, string Version, string? License, string Copyright, Uri? Website, Uri? LicensePage, IReadOnlyList<string> Texts);
