using CommunityToolkit.Mvvm.Input;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.Services;
using DesktopKit.Presentation.ViewModels;
using StarterApp.Core.Settings;
using StarterApp.Presentation.Resources;

namespace StarterApp.Presentation.ViewModels;

/// <summary>The home page: a greeting and one action, in place of what the app is for.</summary>
public sealed partial class HomeViewModel : PageViewModel
{
    private readonly SettingsService<AppSettings> _settings;
    private readonly StatusService _status;

    public HomeViewModel(SettingsService<AppSettings> settings, StatusService status)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        _settings.Changed += (_, _) => OnPropertyChanged(nameof(Greeting));
    }

    public override string Id => "Home";

    public override string Title => Strings.Home_Title;

    public override string Icon => Glyphs.Home;

    public string Greeting => _settings.Current.UserName is { Length: > 0 } name
        ? Strings.Home_GreetingByName.Format(name)
        : Strings.Home_Greeting;

    [RelayCommand]
    private void Act() => _status.Report(Strings.Home_Done);
}
