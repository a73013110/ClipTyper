using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Core.Text;
using ClipTyper.Core.Typing;
using ClipTyper.Windows;

namespace ClipTyper.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private const int ProgressIdle = 0;

    private readonly TypingCoordinator _coordinator;
    private readonly SettingsStore _settingsStore;
    private readonly AppSettings _loadedSettings;
    private GlobalHotkey? _globalHotkey;
    private Hotkey _hotkey;
    private CancellationTokenSource? _operation;

    public MainViewModel(TypingCoordinator coordinator, SettingsStore settingsStore)
    {
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _loadedSettings = _settingsStore.Load();
        ApplySettings(_loadedSettings);
        Status = "就緒。";
    }

    public static IReadOnlyList<KeyValuePair<InputMode, string>> InputModes { get; } =
    [
        new(InputMode.Auto, "自動（按鍵優先，必要時用 Unicode）"),
        new(InputMode.KeyboardOnly, "僅按鍵（無法對應的字元就不送）"),
        new(InputMode.UnicodeOnly, "僅 Unicode"),
    ];

    [ObservableProperty]
    public partial string EditorText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadClipboardCommand), nameof(SendEditorTextCommand), nameof(StopCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial int ProgressValue { get; set; }

    [ObservableProperty]
    public partial int ProgressMaximum { get; set; } = 1;

    [ObservableProperty]
    public partial string HotkeyText { get; set; } = string.Empty;

    // Settings, edited directly in the window and saved on exit.
    [ObservableProperty]
    public partial int CountdownSeconds { get; set; }

    [ObservableProperty]
    public partial InputMode InputMode { get; set; }

    [ObservableProperty]
    public partial int MaxLength { get; set; }

    [ObservableProperty]
    public partial int CharDelayMs { get; set; }

    [ObservableProperty]
    public partial int NewlineDelayMs { get; set; }

    [ObservableProperty]
    public partial int ChunkSize { get; set; }

    [ObservableProperty]
    public partial int ChunkPauseMs { get; set; }

    [ObservableProperty]
    public partial bool ConvertTabsToSpaces { get; set; }

    [ObservableProperty]
    public partial int TabWidth { get; set; }

    [ObservableProperty]
    public partial bool StripLeadingIndentation { get; set; }

    [ObservableProperty]
    public partial bool TrimTrailingWhitespace { get; set; }

    [ObservableProperty]
    public partial bool TrimTrailingNewlines { get; set; }

    [ObservableProperty]
    public partial bool ReplaceNonBreakingSpaces { get; set; }

    /// <summary>Binds the global hotkey once the main window has a handle.</summary>
    public void AttachHotkey(GlobalHotkey globalHotkey)
    {
        _globalHotkey = globalHotkey ?? throw new ArgumentNullException(nameof(globalHotkey));
        ResumeHotkey();
    }

    /// <summary>Releases the hotkey while the user records a new one, so pressing it does not trigger typing.</summary>
    public void SuspendHotkey() => _globalHotkey?.Unregister();

    public void ResumeHotkey()
    {
        if (_globalHotkey is not null && !_globalHotkey.Register(_hotkey))
        {
            Status = $"無法註冊快捷鍵 {_hotkey}，可能已被其他程式使用。請換一組快捷鍵。";
        }
    }

    /// <summary>Records a new hotkey from the key the user pressed. Returns <see langword="false"/> for unsupported keys.</summary>
    public bool TrySetHotkey(KeyModifiers modifiers, ushort virtualKey)
    {
        if (!Hotkey.TryCreate(modifiers, virtualKey, out var hotkey))
        {
            Status = "不支援這組按鍵。請用 Ctrl、Alt 或 Win 搭配 A–Z、0–9、F1–F24、Space、Insert 或 Pause。";
            return false;
        }

        _hotkey = hotkey;
        HotkeyText = hotkey.ToString();
        Status = $"快捷鍵已設為 {hotkey}。";
        return true;
    }

    /// <summary>The global hotkey types the clipboard; pressing it again while busy stops.</summary>
    public Task OnHotkeyPressedAsync()
    {
        if (_operation is not null)
        {
            Stop();
            return Task.CompletedTask;
        }

        return RunExclusiveAsync(async cancellationToken =>
        {
            var text = await ClipboardText.ReadAsync(cancellationToken);
            if (text is null)
            {
                Status = "剪貼簿沒有文字，或暫時無法讀取。";
                return;
            }

            await TypeAsync(text, cancellationToken);
        });
    }

    public void Dispose()
    {
        Stop();
        _globalHotkey?.Dispose();
        try
        {
            _settingsStore.Save(BuildSettings());
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            // Exiting: nothing useful can be done; the previous settings file stays intact (atomic save).
        }
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private Task LoadClipboardAsync() => RunExclusiveAsync(async cancellationToken =>
    {
        var text = await ClipboardText.ReadAsync(cancellationToken);
        if (text is null)
        {
            Status = "剪貼簿沒有文字，或暫時無法讀取。";
            return;
        }

        EditorText = text;
        Status = $"已從剪貼簿載入 {text.Length} 個字元。";
    });

    [RelayCommand(CanExecute = nameof(CanStart))]
    private Task SendEditorTextAsync() => RunExclusiveAsync(async cancellationToken =>
    {
        var text = EditorText;
        for (var remaining = CountdownSeconds; remaining > 0; remaining--)
        {
            Status = $"{remaining} 秒後開始輸入，請切換到目標視窗…（按 {HotkeyText} 或「停止」取消）";
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }

        await TypeAsync(text, cancellationToken);
    });

    [RelayCommand(CanExecute = nameof(IsBusy))]
    private void Stop() => _operation?.Cancel();

    private bool CanStart() => !IsBusy;

    private async Task TypeAsync(string text, CancellationToken cancellationToken)
    {
        var progress = new Progress<TypingProgress>(report =>
        {
            ProgressMaximum = Math.Max(report.Total, 1);
            ProgressValue = report.Typed;
            Status = OutcomeMessages.Describe(report);
        });

        var result = await _coordinator.TypeAsync(text, BuildSettings().Typing, progress, cancellationToken);
        Status = OutcomeMessages.Describe(result);
    }

    /// <summary>Runs one user operation (countdown and/or typing) at a time; <see cref="Stop"/> cancels it.</summary>
    private async Task RunExclusiveAsync(Func<CancellationToken, Task> operation)
    {
        if (_operation is not null)
        {
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _operation = cancellation;
        IsBusy = true;
        ProgressValue = ProgressIdle;
        try
        {
            await operation(cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Status = "已取消。";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The hotkey path has no caller to observe failures, so every operation reports them here.
            Status = $"發生錯誤：{ex.Message}";
        }
        finally
        {
            _operation = null;
            IsBusy = false;
        }
    }

    private void ApplySettings(AppSettings settings)
    {
        _hotkey = settings.Hotkey;
        HotkeyText = settings.Hotkey.ToString();
        CountdownSeconds = settings.CountdownSeconds;

        var typing = settings.Typing;
        InputMode = typing.Mode;
        MaxLength = typing.MaxLength;
        CharDelayMs = typing.Pacing.CharDelayMs;
        NewlineDelayMs = typing.Pacing.NewlineDelayMs;
        ChunkSize = typing.Pacing.ChunkSize;
        ChunkPauseMs = typing.Pacing.ChunkPauseMs;
        ConvertTabsToSpaces = typing.Text.ConvertTabsToSpaces;
        TabWidth = typing.Text.TabWidth;
        StripLeadingIndentation = typing.Text.StripLeadingIndentation;
        TrimTrailingWhitespace = typing.Text.TrimTrailingWhitespace;
        TrimTrailingNewlines = typing.Text.TrimTrailingNewlines;
        ReplaceNonBreakingSpaces = typing.Text.ReplaceNonBreakingSpaces;
    }

    /// <summary>
    /// Builds settings from the window, keeping stored values the window does not show
    /// (start delay, key-release timeout) so a hand-edited settings file is respected.
    /// </summary>
    private AppSettings BuildSettings()
    {
        var stored = _loadedSettings;
        return (stored with
        {
            Hotkey = _hotkey,
            CountdownSeconds = CountdownSeconds,
            Typing = stored.Typing with
            {
                Mode = InputMode,
                MaxLength = MaxLength,
                Pacing = stored.Typing.Pacing with
                {
                    CharDelayMs = CharDelayMs,
                    NewlineDelayMs = NewlineDelayMs,
                    ChunkSize = ChunkSize,
                    ChunkPauseMs = ChunkPauseMs,
                },
                Text = new TextOptions
                {
                    ConvertTabsToSpaces = ConvertTabsToSpaces,
                    TabWidth = TabWidth,
                    StripLeadingIndentation = StripLeadingIndentation,
                    TrimTrailingWhitespace = TrimTrailingWhitespace,
                    TrimTrailingNewlines = TrimTrailingNewlines,
                    ReplaceNonBreakingSpaces = ReplaceNonBreakingSpaces,
                },
            },
        }).Sanitized();
    }
}
