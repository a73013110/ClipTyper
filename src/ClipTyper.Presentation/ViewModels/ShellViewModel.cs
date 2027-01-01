using System.ComponentModel;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>The main window: toolbar, pages, progress, status and the stop action.</summary>
public sealed partial class ShellViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly HotkeyService _hotkeys;
    private readonly PageViewModel[] _pages;

    public ShellViewModel(
        EditorViewModel editor,
        SettingsViewModel settingsPage,
        AboutViewModel aboutPage,
        TypingService typing,
        StatusService status,
        SettingsService settings,
        HotkeyService hotkeys)
    {
        Editor = editor ?? throw new ArgumentNullException(nameof(editor));
        SettingsPage = settingsPage ?? throw new ArgumentNullException(nameof(settingsPage));
        AboutPage = aboutPage ?? throw new ArgumentNullException(nameof(aboutPage));
        Typing = typing ?? throw new ArgumentNullException(nameof(typing));
        Status = status ?? throw new ArgumentNullException(nameof(status));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _hotkeys = hotkeys ?? throw new ArgumentNullException(nameof(hotkeys));

        _settings.Changed += OnSettingsChanged;
        _hotkeys.PropertyChanged += OnHotkeysPropertyChanged;
        Typing.PropertyChanged += OnTypingPropertyChanged;

        _pages = [Editor, SettingsPage, AboutPage];
        Editor.IsOpen = true;
        foreach (var page in _pages)
        {
            page.PropertyChanged += OnPagePropertyChanged;
        }
    }

    public EditorViewModel Editor { get; }

    public SettingsViewModel SettingsPage { get; }

    public AboutViewModel AboutPage { get; }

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

    /// <summary>Keeps exactly one page open: one that opens takes the place of the others, and the editor that of one that closes.</summary>
    private void OnPagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(PageViewModel.IsOpen))
        {
            return;
        }

        if (sender is PageViewModel { IsOpen: true } opened)
        {
            foreach (var page in _pages)
            {
                page.IsOpen = page == opened;
            }
        }
        else if (!Array.Exists(_pages, page => page.IsOpen))
        {
            Editor.IsOpen = true;
        }
    }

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
