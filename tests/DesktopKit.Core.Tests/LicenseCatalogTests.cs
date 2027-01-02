using System.Text;
using DesktopKit.Core.Licensing;

namespace DesktopKit.Core.Tests;

public sealed class LicenseCatalogTests
{
    private readonly Dictionary<string, string> _embedded = new()
    {
        ["licenses/index.tsv"] =
            "MyApp\t1.2.3\tApache-2.0\tCopyright © me\thttps://example.com/me\t\tAA\r\n"
            + "Package\t4.5.6\tMIT\t© them\thttps://example.com/them\t\tBB CC\r\n"
            + "Platform\t7.8.9\t\t© others\t\thttps://example.com/terms\t\r\n",
        ["licenses/AA"] = "Apache",
        ["licenses/BB"] = "MIT\r\nas is\r\n",
        ["licenses/CC"] = "Notices",
    };

    private LicenseCatalog Catalog => new(
        name => _embedded.TryGetValue(name, out var text) ? new MemoryStream(Encoding.UTF8.GetBytes(text)) : null);

    [Fact]
    public void Lists_what_the_build_wrote()
    {
        var components = Catalog.ReadComponents();

        Assert.Equal(["MyApp", "Package", "Platform"], components.Select(component => component.Name));
        Assert.Equal(("4.5.6", "MIT", "© them"), (components[1].Version, components[1].License, components[1].Copyright));
        Assert.Equal(new Uri("https://example.com/them"), components[1].Website);
        Assert.Null(components[1].LicensePage);

        Assert.Null(components[2].License);
        Assert.Null(components[2].Website);
        Assert.Equal(new Uri("https://example.com/terms"), components[2].LicensePage);
        Assert.Empty(components[2].Texts);
    }

    [Fact]
    public void Joins_the_license_and_the_notices_of_a_component()
    {
        var text = Catalog.ReadText(Catalog.ReadComponents()[1]);

        Assert.StartsWith("MIT\nas is\n\n", text, StringComparison.Ordinal);
        Assert.EndsWith("\n\nNotices", text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_program_built_without_its_licenses_is_refused() =>
        Assert.Throws<InvalidOperationException>(() => LicenseCatalog.FromAssembly(typeof(FactAttribute).Assembly).ReadComponents());
}
