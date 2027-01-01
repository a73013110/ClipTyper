using ClipTyper.Core.Desktop;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;
using CommunityToolkit.Mvvm.Input;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>The about page: the version, and the way to the source code and the license.</summary>
public sealed partial class AboutViewModel : PageViewModel
{
    /// <summary>As many characters of a commit as GitHub shows; enough to find it.</summary>
    private const int ShortCommitLength = 7;

    private readonly IWebBrowser _browser;
    private readonly StatusService _status;

    public AboutViewModel(AppInfo app, IWebBrowser browser, StatusService status)
    {
        App = app ?? throw new ArgumentNullException(nameof(app));
        _browser = browser ?? throw new ArgumentNullException(nameof(browser));
        _status = status ?? throw new ArgumentNullException(nameof(status));
    }

    public AppInfo App { get; }

    /// <summary>Which commit this is, to go with a bug report; <see langword="null"/> when the build did not know.</summary>
    public string? Build => App.Commit is { } commit
        ? Strings.About_Commit.Format(commit[..Math.Min(commit.Length, ShortCommitLength)])
        : null;

    /// <summary>The repository's address as people write it, without the scheme.</summary>
    public string RepositoryName => App.Repository.Host + App.Repository.AbsolutePath;

    [RelayCommand]
    private void OpenLink(Uri address)
    {
        if (!_browser.Open(address))
        {
            _status.Report(Strings.Status_BrowserUnavailable.Format(address));
        }
    }
}
