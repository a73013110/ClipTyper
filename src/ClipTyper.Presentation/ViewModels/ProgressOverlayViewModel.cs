using System.ComponentModel;
using ClipTyper.Core.Settings;
using ClipTyper.Presentation.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopKit.Presentation.Services;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>
/// The small window that floats above the others while the app types: progress, time left and why typing stopped. It goes
/// away by itself, except while an interrupted text can be resumed: what is pending stays in sight until the user resumes
/// it or closes the window, which gives it up.
/// </summary>
public sealed partial class ProgressOverlayViewModel : ObservableObject
{
    internal static readonly TimeSpan CompletedDuration = TimeSpan.FromSeconds(3);

    /// <summary>Longer than for a success: there is a reason to read.</summary>
    internal static readonly TimeSpan StoppedDuration = TimeSpan.FromSeconds(8);

    private readonly HotkeyService _hotkeys;
    private readonly SettingsService<AppSettings> _settings;
    private readonly TimeProvider _time;
    private CancellationTokenSource? _closing;

    public ProgressOverlayViewModel(TypingService typing, HotkeyService hotkeys, SettingsService<AppSettings> settings, TimeProvider timeProvider)
    {
        Typing = typing ?? throw new ArgumentNullException(nameof(typing));
        _hotkeys = hotkeys ?? throw new ArgumentNullException(nameof(hotkeys));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _time = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

        Typing.PropertyChanged += OnTypingPropertyChanged;
        _hotkeys.PropertyChanged += OnHotkeysPropertyChanged;
        _settings.Changed += OnSettingsChanged;
    }

    /// <summary>What is being typed, or how it ended.</summary>
    public TypingService Typing { get; }

    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    /// <summary>Keys that resume, e.g. Ctrl, Alt, V; empty when the hotkey could not be registered.</summary>
    public IReadOnlyList<string> ResumeKeys => _hotkeys.ActiveResumeHotkey?.GetKeyLabels() ?? [];

    /// <summary>Resumes at once: clicking the overlay leaves the focus, and so the target, where it is.</summary>
    [RelayCommand]
    private Task ResumeAsync() => Typing.ResumeAsync();

    [RelayCommand]
    private void Dismiss()
    {
        Typing.DiscardUnfinished();
        Close();
    }

    private void OnTypingPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TypingService.Activity))
        {
            ShowActivity();
        }
    }

    private void OnHotkeysPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(HotkeyService.ActiveResumeHotkey))
        {
            OnPropertyChanged(nameof(ResumeKeys));
        }
    }

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        if (!_settings.Current.ShowProgressOverlay)
        {
            Close();
        }
    }

    private void ShowActivity()
    {
        if (!_settings.Current.ShowProgressOverlay)
        {
            return;
        }

        _closing?.Cancel();
        _closing = null;
        IsOpen = true;
        if (Typing.Activity.IsFinished && Typing.Unfinished is null)
        {
            _closing = new CancellationTokenSource();
            _ = CloseAfterAsync(
                Typing.Activity.Stage == TypingStage.Completed ? CompletedDuration : StoppedDuration, _closing.Token);
        }
    }

    private async Task CloseAfterAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, _time, cancellationToken);
            Close();
        }
        catch (OperationCanceledException)
        {
            // Something newer is on show, or the overlay is closed already.
        }
    }

    private void Close()
    {
        _closing?.Cancel();
        _closing = null;
        IsOpen = false;
    }
}
