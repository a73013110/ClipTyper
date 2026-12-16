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
    private CancellationTokenSource? _operation;

    public MainViewModel(TypingCoordinator coordinator, SettingsStore settingsStore)
    {
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _loadedSettings = _settingsStore.Load();
        ApplySettings(_loadedSettings);
        Status = "就緒。";
    }

    public static IReadOnlyList<InputModeOption> InputModes { get; } =
    [
        new(InputMode.Unicode, "Unicode", "建議。直接送出字元本身，不受鍵盤配置、Shift 與輸入法影響。"),
        new(InputMode.Keyboard, "模擬按鍵", "每個字元都模擬成按鍵，只給不收 Unicode 的目標，例如虛擬機主控台。"),
    ];

    [ObservableProperty]
    public partial string EditorText { get; set; } = string.Empty;

    /// <summary>Character and line count of the editor text, e.g. "1,234 個字元 · 56 行"; empty when there is no text.</summary>
    [ObservableProperty]
    public partial string EditorSummary { get; private set; } = string.Empty;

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
    [NotifyPropertyChangedFor(nameof(HotkeyKeys), nameof(TrayToolTip))]
    public partial Hotkey Hotkey { get; private set; }

    /// <summary>Keys of the global hotkey, e.g. Ctrl, Shift, V.</summary>
    public IReadOnlyList<string> HotkeyKeys => Hotkey.GetKeyLabels();

    /// <summary>Shown when pointing at the notification-area icon.</summary>
    public string TrayToolTip => $"ClipTyper\n按 {Hotkey} 輸入剪貼簿文字";

    /// <summary>
    /// <see langword="true"/> while the user records a new hotkey. The current one is released meanwhile, so pressing it
    /// records it instead of typing; setting this back to <see langword="false"/> registers the hotkey again.
    /// </summary>
    [ObservableProperty]
    public partial bool IsRecordingHotkey { get; set; }

    // Settings, edited directly in the window and saved on exit.
    [ObservableProperty]
    public partial int CountdownSeconds { get; set; }

    [ObservableProperty]
    public partial InputMode InputMode { get; set; }

    [ObservableProperty]
    public partial int MaxLength { get; set; }

    [ObservableProperty]
    public partial bool CloseCompletionLists { get; set; }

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

    [ObservableProperty]
    public partial bool ConvertFullWidthToHalfWidth { get; set; }

    /// <summary>Binds the global hotkey once the main window has a handle.</summary>
    public void AttachHotkey(GlobalHotkey globalHotkey)
    {
        _globalHotkey = globalHotkey ?? throw new ArgumentNullException(nameof(globalHotkey));
        RegisterHotkey();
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
            Status = $"{remaining} 秒後開始輸入，請切換到目標視窗…（按 {Hotkey} 或「停止」取消）";
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }

        await TypeAsync(text, cancellationToken);
    });

    [RelayCommand(CanExecute = nameof(IsBusy))]
    private void Stop() => _operation?.Cancel();

    /// <summary>Sets the hotkey from a combination the user pressed, and ends recording when it is valid.</summary>
    [RelayCommand]
    private void RecordHotkey(KeyCombination keys)
    {
        if (!Hotkey.TryCreate(keys.Modifiers, keys.VirtualKey, out var hotkey))
        {
            Status = "不支援這組按鍵。請用 Ctrl、Alt 或 Win 搭配 A–Z、0–9、F1–F24、Space、Insert 或 Pause。";
            return;
        }

        Hotkey = hotkey;
        Status = $"快捷鍵已設為 {hotkey}。";
        IsRecordingHotkey = false;
    }

    private bool CanStart() => !IsBusy;

    partial void OnEditorTextChanged(string value) =>
        EditorSummary = value.Length == 0
            ? string.Empty
            : $"{value.Length:N0} 個字元 · {value.AsSpan().Count('\n') + 1:N0} 行";

    partial void OnIsRecordingHotkeyChanged(bool value)
    {
        if (value)
        {
            _globalHotkey?.Unregister();
        }
        else
        {
            RegisterHotkey();
        }
    }

    private void RegisterHotkey()
    {
        if (_globalHotkey is not null && !_globalHotkey.Register(Hotkey))
        {
            Status = $"無法註冊快捷鍵 {Hotkey}，可能已被其他程式使用。請換一組快捷鍵。";
        }
    }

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
        Hotkey = settings.Hotkey;
        CountdownSeconds = settings.CountdownSeconds;

        var typing = settings.Typing;
        InputMode = typing.Mode;
        MaxLength = typing.MaxLength;
        CloseCompletionLists = typing.CloseCompletionLists;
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
        ConvertFullWidthToHalfWidth = typing.Text.ConvertFullWidthToHalfWidth;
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
            Hotkey = Hotkey,
            CountdownSeconds = CountdownSeconds,
            Typing = stored.Typing with
            {
                Mode = InputMode,
                MaxLength = MaxLength,
                CloseCompletionLists = CloseCompletionLists,
                Pacing = stored.Typing.Pacing with
                {
                    CharDelayMs = CharDelayMs,
                    NewlineDelayMs = NewlineDelayMs,
                    ChunkSize = ChunkSize,
                    ChunkPauseMs = ChunkPauseMs,
                },
                Text = stored.Typing.Text with
                {
                    ConvertTabsToSpaces = ConvertTabsToSpaces,
                    TabWidth = TabWidth,
                    StripLeadingIndentation = StripLeadingIndentation,
                    TrimTrailingWhitespace = TrimTrailingWhitespace,
                    TrimTrailingNewlines = TrimTrailingNewlines,
                    ReplaceNonBreakingSpaces = ReplaceNonBreakingSpaces,
                    ConvertFullWidthToHalfWidth = ConvertFullWidthToHalfWidth,
                },
            },
        }).Sanitized();
    }
}
