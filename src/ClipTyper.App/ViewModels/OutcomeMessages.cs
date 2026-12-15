using ClipTyper.Core.Typing;

namespace ClipTyper.App.ViewModels;

/// <summary>User-facing (Traditional Chinese) text for typing results.</summary>
internal static class OutcomeMessages
{
    public static string Describe(TypingResult result)
    {
        var count = $"（已輸入 {result.Typed}/{result.Total} 個字元）";
        return result.Outcome switch
        {
            TypingOutcome.Completed => $"完成：已輸入 {result.Total} 個字元。",
            TypingOutcome.Cancelled => result.Total == 0 ? "已取消。" : $"已取消{count}。",
            TypingOutcome.InterruptedByInput => $"偵測到鍵盤或滑鼠操作，已中斷{count}。",
            TypingOutcome.FocusChanged => $"焦點視窗已改變，已中斷{count}。",
            TypingOutcome.InputBlocked => $"Windows 拒絕了模擬輸入{count}。目標視窗可能以系統管理員身分執行，請以相同權限執行 ClipTyper。",
            TypingOutcome.KeysStillHeld => "仍有按鍵被按住，已放棄輸入。請放開所有按鍵後再試。",
            TypingOutcome.Busy => "正在輸入中。",
            TypingOutcome.EmptyText => "沒有可輸入的文字。",
            TypingOutcome.TooLong => $"文字太長（{result.Detail} 字元），已拒絕輸入。可在設定中調高「最大字數」。",
            TypingOutcome.NoTargetWindow => "找不到目前的焦點視窗。",
            TypingOutcome.TargetIsSelf => "焦點仍在 ClipTyper 上。倒數送出時請在倒數期間點選目標視窗；使用快捷鍵時請先點選目標視窗。",
            TypingOutcome.UnsupportedCharacters => $"目前的鍵盤配置無法用按鍵輸入這些字元：{result.Detail}。請改用「自動」或「僅 Unicode」模式。",
            _ => result.Outcome.ToString(),
        };
    }

    public static string Describe(TypingProgress progress) => progress.Phase switch
    {
        TypingPhase.WaitingForKeyRelease => "請放開所有按鍵…",
        _ => $"正在輸入到「{progress.TargetTitle}」：{progress.Typed}/{progress.Total}（按 Esc、任意鍵或點滑鼠即可中斷）",
    };
}
