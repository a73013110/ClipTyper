using CommunityToolkit.Mvvm.Input;
using DesktopKit.Core;
using DesktopKit.Core.Desktop;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.Services;

namespace DesktopKit.Presentation.ViewModels;

/// <summary>The about page: the version, and the way to the source code and the licenses.</summary>
public sealed partial class AboutViewModel : PageViewModel
{
    /// <summary>As many characters of a commit as GitHub shows; enough to find it.</summary>
    private const int ShortCommitLength = 7;

    private readonly LicensesViewModel _licenses;
    private readonly IWebBrowser _browser;
    private readonly StatusService _status;

    public AboutViewModel(AppInfo app, LicensesViewModel licenses, IWebBrowser browser, StatusService status)
    {
        App = app ?? throw new ArgumentNullException(nameof(app));
        _licenses = licenses ?? throw new ArgumentNullException(nameof(licenses));
        _browser = browser ?? throw new ArgumentNullException(nameof(browser));
        _status = status ?? throw new ArgumentNullException(nameof(status));
    }

    public override string Id => "About";

    public override string Title => KitStrings.About_Title;

    public override string Icon => Glyphs.Info;

    public AppInfo App { get; }

    /// <summary>Which commit this is, to go with a bug report; <see langword="null"/> when the build did not know.</summary>
    public string? Build => App.Commit is { } commit
        ? KitStrings.About_Commit.Format(commit[..Math.Min(commit.Length, ShortCommitLength)])
        : null;

    /// <summary>The repository's address as people write it, without the scheme.</summary>
    public string RepositoryName => App.Repository.Host + App.Repository.AbsolutePath;

    public string LicenseSummary => KitStrings.About_LicenseSummary.Format(App.License);

    [RelayCommand]
    private void OpenRepository()
    {
        if (!_browser.Open(App.Repository))
        {
            _status.Report(KitStrings.Status_BrowserUnavailable.Format(App.Repository));
        }
    }

    [RelayCommand]
    private void OpenLicenses() => _licenses.IsOpen = true;
}
