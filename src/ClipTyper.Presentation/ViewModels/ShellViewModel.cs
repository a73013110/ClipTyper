using System.ComponentModel;
using ClipTyper.Presentation.Resources;
using ClipTyper.Presentation.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>The main window: toolbar, the editor and settings pages, progress, status and the stop action.</summary>
public sealed partial class ShellViewModel : ObservableObject
{
    private readonly SettingsService _settings;

    public ShellViewModel(
        EditorViewModel editor,
        SettingsViewModel settingsPage,
        TypingService typing,
        StatusService status,
        SettingsService settings)
    {
        Editor = editor ?? throw new ArgumentNullException(nameof(editor));
        SettingsPage = settingsPage ?? throw new ArgumentNullException(nameof(settingsPage));
        Typing = typing ?? throw new ArgumentNullException(nameof(typing));
        Status = status ?? throw new ArgumentNullException(nameof(status));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        _settings.Changed += OnSettingsChanged;
        Typing.PropertyChanged += OnTypingPropertyChanged;
    }

    public EditorViewModel Editor { get; }

    public SettingsViewModel SettingsPage { get; }

    /// <summary>Progress and busy state of the running operation.</summary>
    public TypingService Typing { get; }

    public StatusService Status { get; }

    /// <summary>Whether the settings page is shown instead of the editor.</summary>
    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    /// <summary>Keys of the global hotkey, e.g. Ctrl, Shift, V.</summary>
    public IReadOnlyList<string> HotkeyKeys => _settings.Current.Hotkey.GetKeyLabels();

    /// <summary>Shown when pointing at the notification-area icon.</summary>
    public string TrayToolTip => Strings.Tray_ToolTip.Format(_settings.Current.Hotkey);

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
}
