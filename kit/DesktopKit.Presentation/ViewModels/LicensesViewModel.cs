using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopKit.Core.Desktop;
using DesktopKit.Core.Licensing;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.Services;

namespace DesktopKit.Presentation.ViewModels;

/// <summary>The licenses of the program and of everything inside it, which the about page leads to.</summary>
public sealed partial class LicensesViewModel : PageViewModel
{
    private readonly LicenseCatalog _catalog;
    private readonly IWebBrowser _browser;
    private readonly StatusService _status;

    public LicensesViewModel(LicenseCatalog catalog, IWebBrowser browser, StatusService status)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _browser = browser ?? throw new ArgumentNullException(nameof(browser));
        _status = status ?? throw new ArgumentNullException(nameof(status));
    }

    public override string Id => "Licenses";

    public override string Title => KitStrings.Licenses_Title;

    public override string Icon => Glyphs.Certificate;

    public override Type Parent => typeof(AboutViewModel);

    /// <summary>The program first. Read when the page is first opened.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<LicensedComponent> Components { get; private set; } = [];

    /// <summary>The one whose license is shown; <see langword="null"/> only before the page is first opened.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text), nameof(Website))]
    public partial LicensedComponent? Selected { get; set; }

    /// <summary>The selected component's license and notices, or where they are.</summary>
    public string Text =>
        Selected is not { } component ? string.Empty
        : component.LicensePage is { } page ? KitStrings.Licenses_Elsewhere.Format(page)
        : _catalog.ReadText(component);

    /// <summary>Where to read more about the selected component: its license, when the program does not have the text, or its website.</summary>
    public Uri? Website => Selected?.LicensePage ?? Selected?.Website;

    /// <summary>Such as "10.0.16 · MIT", under a component's name.</summary>
    public static string Summarize(string version, string? license) => $"{version} · {license ?? KitStrings.Licenses_OwnTerms}";

    protected override void OnOpening()
    {
        if (Components.Count == 0)
        {
            Components = _catalog.ReadComponents();
            Selected = Components[0];
        }
    }

    [RelayCommand]
    private void OpenWebsite()
    {
        if (Website is { } address && !_browser.Open(address))
        {
            _status.Report(KitStrings.Status_BrowserUnavailable.Format(address));
        }
    }
}
