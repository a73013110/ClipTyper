using System.ComponentModel;
using ClipTyper.Core.Settings;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.Services;
using DesktopKit.Presentation.ViewModels;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>The main window: toolbar, pages, progress, status and the stop action.</summary>
public sealed partial class ShellViewModel : ObservableObject, IShellViewModel
{
    private readonly SettingsService<AppSettings> _settings;
    private readonly HotkeyService _hotkeys;

    public ShellViewModel(
        PageNavigator navigator,
        EditorViewModel editor,
        TypingService typing,
        StatusService status,
        SettingsService<AppSettings> settings,
        HotkeyService hotkeys)
    {
        Navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
        Editor = editor ?? throw new ArgumentNullException(nameof(editor));
        Typing = typing ?? throw new ArgumentNullException(nameof(typing));
        Status = status ?? throw new ArgumentNullException(nameof(status));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _hotkeys = hotkeys ?? throw new ArgumentNullException(nameof(hotkeys));

        _settings.Changed += OnSettingsChanged;
        _hotkeys.PropertyChanged += OnHotkeysPropertyChanged;
        Typing.PropertyChanged += OnTypingPropertyChanged;
    }

    public PageNavigator Navigator { get; }

    /// <summary>The home page, whose actions are in the window's toolbar.</summary>
    public EditorViewModel Editor { get; }

    /// <summary>Progress and busy state of the running operation.</summary>
    public TypingService Typing { get; }

    public StatusService Status { get; }

    /// <summary>Keys of the global hotkey, e.g. Ctrl, Shift, V.</summary>
    public IReadOnlyList<string> HotkeyKeys => _settings.Current.Hotkey.GetKeyLabels();

    /// <summary>Shown when pointing at the notification-area icon: what the hotkeys do right now.</summary>
    public string TrayToolTip => _hotkeys.ActiveResumeHotkey is { } resume
        ? $"{TypeToolTip}\n{Strings.Tray_ToolTipResume.Format(resume)}"
        : TypeToolTip;

    private string TypeToolTip => Strings.Tray_ToolTip.Format(_settings.Current.Hotkey);

    /// <summary>After a countdown, like sending: this window has the focus when its button is pressed.</summary>
    [RelayCommand]
    private Task ResumeAsync() => Typing.ResumeAfterCountdownAsync();

    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop() => Typing.Stop();

    private bool CanStop() => Typing.IsBusy;

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(HotkeyKeys));
        OnPropertyChanged(nameof(TrayToolTip));
    }

    private void OnTypingPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TypingService.IsBusy))
        {
            StopCommand.NotifyCanExecuteChanged();
        }
    }

    private void OnHotkeysPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(HotkeyService.ActiveResumeHotkey))
        {
            OnPropertyChanged(nameof(TrayToolTip));
        }
    }
}
