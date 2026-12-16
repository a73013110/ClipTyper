using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using ClipTyper.Core.Input;
using ClipTyper.Core.Text;
using ClipTyper.Windows;

namespace ClipTyper.InputLab;

/// <summary>
/// <c>target --dir D</c>: a text box that records what it receives, driven through files in D (it may run in
/// another Windows session, e.g. inside a Remote Desktop session on the same machine).
/// <c>run --dir D --text F [--focus PROCESS] [--tag T] [--only a,b]</c>: types F into the target once per strategy and compares.
/// <c>app --exe X [--args "A {file}"] --file F --text T [--only a,b]</c>: types T into a real editor opened on F,
/// saves with Ctrl+S and compares the saved file.
/// </summary>
internal static partial class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var options = Options.Parse(args);
        return args.FirstOrDefault() switch
        {
            "target" => Target.Run(options.Require("dir"), options.Get("ime")),
            "run" => Driver.Run(options),
            "app" => Driver.RunApp(options),
            _ => Usage(),
        };
    }

    private static int Usage()
    {
        Console.Error.WriteLine("usage: target --dir D | run --dir D --text F [--focus PROCESS] | app --exe X [--args A] --file F --text T");
        return 2;
    }

    internal static void BringToFront(nint window)
    {
        // Windows only lets the process that received the last input take the foreground. An injected F24 tap
        // satisfies that rule without typing anything (an Alt tap would put WPF into menu mode).
        Native.keybd_event(0x87, 0, 0, 0);
        Native.keybd_event(0x87, 0, 2, 0);
        Native.SetForegroundWindow(window);
    }

    internal static string LayoutOf(nint window) =>
        ClipTyper.Windows.Native.NativeMethods.GetKeyboardLayout(ClipTyper.Windows.Native.NativeMethods.GetWindowThreadProcessId(window, out _)).ToString("x8");

    internal static partial class Native
    {
        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool SetForegroundWindow(nint window);

        [LibraryImport("user32.dll")]
        public static partial nint GetForegroundWindow();

        [LibraryImport("user32.dll")]
        public static partial void keybd_event(byte vk, byte scan, uint flags, nuint extraInfo);
    }
}

internal sealed class Options(Dictionary<string, string> values)
{
    public static Options Parse(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 1; i + 1 < args.Length; i += 2)
        {
            values[args[i].TrimStart('-')] = args[i + 1];
        }

        return new Options(values);
    }

    public string Require(string name) => values.TryGetValue(name, out var value) ? value : throw new ArgumentException($"--{name} is required");

    public string? Get(string name) => values.GetValueOrDefault(name);
}

/// <summary>The receiving side. Commands: cmd.txt = "reset ID". Replies: ready.txt, ack-ID.txt, result-ID.txt.</summary>
internal static class Target
{
    private static readonly TimeSpan Idle = TimeSpan.FromSeconds(3);

    public static int Run(string dir, string? ime)
    {
        Directory.CreateDirectory(dir);
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        var box = new TextBox
        {
            AcceptsReturn = true,
            AcceptsTab = true,
            TextWrapping = TextWrapping.NoWrap,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 14,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };
        var window = new Window { Title = "ClipTyper InputLab", Content = box, Width = 1000, Height = 600, Topmost = true };

        string? current = null;
        var lastChange = DateTime.MaxValue;
        var written = true;
        var trace = new StringBuilder();
        Ime.Trace(box, line => trace.AppendLine($"{DateTime.UtcNow:HH:mm:ss.fff} {line}"));
        box.TextChanged += (_, _) =>
        {
            lastChange = DateTime.UtcNow;
            written = false;
        };

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        timer.Tick += (_, _) =>
        {
            var cmdPath = Path.Combine(dir, "cmd.txt");
            if (File.Exists(cmdPath))
            {
                var parts = File.ReadAllText(cmdPath).Trim().Split(' ');
                File.Delete(cmdPath);
                if (parts is ["reset", var id, ..])
                {
                    ime = parts.Length > 2 ? parts[2] : ime;
                    current = id;
                    box.Clear();
                    trace.Clear();
                    written = true;
                    lastChange = DateTime.MaxValue;
                    Program.BringToFront(new WindowInteropHelper(window).Handle);
                    window.Activate();
                    box.Focus();
                    if (parts.Length > 2)
                    {
                        Ime.Activate(box, parts[2]);
                    }

                    var focused = Program.Native.GetForegroundWindow() == new WindowInteropHelper(window).Handle;
                    File.WriteAllText(Path.Combine(dir, $"ack-{id}.txt"), (focused ? "focused" : "not-focused") + (ime is null ? string.Empty : $" ({Ime.Describe()})"));
                }
            }

            if (current is not null && !written && DateTime.UtcNow - lastChange >= Idle)
            {
                File.WriteAllText(Path.Combine(dir, $"trace-{current}.txt"), trace.ToString(), new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(dir, $"result-{current}.txt"), box.Text, new UTF8Encoding(false));
                written = true;
            }
        };

        window.Loaded += (_, _) =>
        {
            box.Focus();
            var state = ime is null ? string.Empty : " " + Ime.Activate(box, ime);
            timer.Start();
            File.WriteAllText(Path.Combine(dir, "ready.txt"), Environment.UserName + state);
        };

        return app.Run(window);
    }
}

/// <summary>The typing side: one trial per strategy against a running target.</summary>
internal static class Driver
{
    private sealed record Strategy(string Name, Func<string, IKeyboardLayout, IReadOnlyList<Keystroke>> Plan, int DelayMs = 15, Func<Keystroke, bool>? Sender = null, bool SuspendInputMethod = false);

    private static readonly Win32TypingPlatform Platform = new();

    private static readonly Strategy[] Strategies =
    [
        new("product", (t, l) => KeystrokePlanner.Create(t, InputMode.Unicode, l).Keystrokes, SuspendInputMethod: true),
        new("unicode", (t, l) => KeystrokePlanner.Create(t, InputMode.Unicode, l).Keystrokes),
        new("unicode-slow", (t, l) => KeystrokePlanner.Create(t, InputMode.Unicode, l).Keystrokes, 120),
        new("unicode-enter-vk", (t, l) => KeystrokePlanner.Create(t, InputMode.Unicode, l).Keystrokes, Sender: LabSender.VirtualKeyAndScanCode),
        new("unicode-shift-flush", (t, l) => KeystrokePlanner.Create(t, InputMode.Unicode, l).Keystrokes, Sender: LabSender.ShiftFlush),
        new("unicode-ctrl-flush", (t, l) => KeystrokePlanner.Create(t, InputMode.Unicode, l).Keystrokes, Sender: LabSender.CtrlFlush),
        new("unicode-ctrl-held", (t, l) => KeystrokePlanner.Create(t, InputMode.Unicode, l).Keystrokes, Sender: LabSender.CtrlHeld),
        new("mixed", Mixed), // Version 1's default: keys where the layout has them, Unicode for the rest.
        new("mixed-slow", Mixed, 120),
    ];

    private static IReadOnlyList<Keystroke> Mixed(string text, IKeyboardLayout layout) =>
    [
        .. text.EnumerateRunes().Select(r => KeystrokePlanner.Create(r.ToString(), InputMode.Keyboard, layout) is { IsSuccess: true } plan
            ? plan.Keystrokes[0]
            : Keystroke.ForUnicode(r)),
    ];

    public static int Run(Options options)
    {
        var dir = options.Require("dir");
        var raw = File.ReadAllText(options.Require("text"));
        var text = TextNormalizer.Normalize(raw, new ClipTyper.Core.Text.TextOptions());
        var focusProcess = options.Get("focus");
        var only = options.Get("only")?.Split(',');
        var tag = options.Get("tag") ?? "t";
        var targetIme = options.Get("target-ime");
        var focusIme = options.Get("ime");

        var failures = 0;
        var trial = 0;
        foreach (var strategy in Strategies.Where(s => only is null || only.Contains(s.Name)))
        {
            var id = $"{tag}{++trial}-{strategy.Name}";
            File.WriteAllText(Path.Combine(dir, "cmd.txt"), $"reset {id} {targetIme}".TrimEnd());
            var ack = WaitForFile(Path.Combine(dir, $"ack-{id}.txt"), TimeSpan.FromSeconds(60));
            Thread.Sleep(500);

            nint focusWindow = 0;
            if (focusProcess is not null)
            {
                focusWindow = Process.GetProcessesByName(focusProcess).Select(p => p.MainWindowHandle).FirstOrDefault(h => h != 0);
                Program.BringToFront(focusWindow);
                Thread.Sleep(1000);
                if (focusIme is not null)
                {
                    Console.WriteLine($"   {focusProcess} input method: {ExternalIme.Apply(focusWindow, focusIme)}");
                }
            }

            var foreground = Program.Native.GetForegroundWindow();
            var layout = new Win32TypingPlatform().GetKeyboardLayout(new ClipTyper.Core.Typing.TargetWindow(foreground, string.Empty, false));
            var keystrokes = strategy.Plan(text, layout);
            Console.WriteLine($"== {id}: ack={ack}, foreground={foreground:x} (wanted {focusWindow:x}), layout={Program.LayoutOf(foreground)}, {keystrokes.Count} keystrokes, {strategy.DelayMs} ms");

            using (strategy.SuspendInputMethod ? Platform.SuspendInputMethod(new ClipTyper.Core.Typing.TargetWindow(foreground, string.Empty, false)) : null)
            {
                foreach (var keystroke in keystrokes)
                {
                    if (!(strategy.Sender?.Invoke(keystroke) ?? Win32KeySender.Instance.Send(keystroke)))
                    {
                        Console.WriteLine("   SendInput refused the input");
                        break;
                    }

                    Thread.Sleep(strategy.DelayMs);
                }

                if (focusIme is not null)
                {
                    Console.WriteLine($"   while typing: {ExternalIme.Describe(foreground)}");
                }
            }

            if (focusIme is not null)
            {
                Console.WriteLine($"   after typing: {ExternalIme.Describe(foreground)}");
            }

            var result = WaitForFile(Path.Combine(dir, $"result-{id}.txt"), TimeSpan.FromSeconds(60));
            var received = (result ?? "<no result>").Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
            if (received == text)
            {
                Console.WriteLine("   PASS");
            }
            else
            {
                failures++;
                Console.WriteLine("   FAIL");
                Report(text, received);
                var trace = Path.Combine(dir, $"trace-{id}.txt");
                if (File.Exists(trace))
                {
                    foreach (var line in File.ReadLines(trace).Take(400))
                    {
                        Console.WriteLine($"   | {line}");
                    }
                }
            }
        }

        return failures == 0 ? 0 : 1;
    }

    public static int RunApp(Options options)
    {
        var exe = options.Require("exe");
        var file = Path.GetFullPath(options.Require("file"));
        var arguments = (options.Get("args") ?? "\"{file}\"").Replace("{file}", file, StringComparison.Ordinal);
        var text = TextNormalizer.Normalize(File.ReadAllText(options.Require("text")), new ClipTyper.Core.Text.TextOptions());
        var only = options.Get("only")?.Split(',');
        var startSeconds = int.Parse(options.Get("start") ?? "60", System.Globalization.CultureInfo.InvariantCulture);
        var name = Path.GetFileNameWithoutExtension(exe);

        var failures = 0;
        foreach (var strategy in Strategies.Where(s => only is null || only.Contains(s.Name)))
        {
            File.WriteAllText(file, string.Empty, new UTF8Encoding(true));
            using var process = Process.Start(new ProcessStartInfo(exe, arguments) { UseShellExecute = true });
            var window = WaitForEditor(name, Path.GetFileName(file), options.Get("editor"), options.Get("dismiss")?.Split(';') ?? [], TimeSpan.FromSeconds(startSeconds));
            if (window == 0)
            {
                failures++;
                Console.WriteLine($"== {name}/{strategy.Name}: no window with the file name");
                KillAll(name);
                continue;
            }

            Program.BringToFront(window);
            Thread.Sleep(3000);
            if (options.Get("ime") is { } appIme)
            {
                Console.WriteLine($"   input method: {ExternalIme.Apply(Program.Native.GetForegroundWindow(), appIme)}");
            }

            var foreground = Program.Native.GetForegroundWindow();
            var layout = new Win32TypingPlatform().GetKeyboardLayout(new ClipTyper.Core.Typing.TargetWindow(foreground, string.Empty, false));
            var keystrokes = strategy.Plan(text, layout);
            Console.WriteLine($"== {name}/{strategy.Name}: foreground={foreground:x} (wanted {window:x}), layout={Program.LayoutOf(foreground)}, {keystrokes.Count} keystrokes, {strategy.DelayMs} ms");
            var shotAt = options.Get("shot-after")?.EnumerateRunes().ToHashSet() ?? [];
            using (strategy.SuspendInputMethod ? Platform.SuspendInputMethod(new ClipTyper.Core.Typing.TargetWindow(foreground, string.Empty, false)) : null)
            {
                if (options.Get("ime") is not null)
                {
                    Console.WriteLine($"   while typing: {ExternalIme.Describe(foreground)}");
                }

                foreach (var keystroke in keystrokes)
                {
                    if (!(strategy.Sender?.Invoke(keystroke) ?? Win32KeySender.Instance.Send(keystroke)))
                    {
                        Console.WriteLine("   SendInput refused the input");
                        break;
                    }

                    Thread.Sleep(strategy.DelayMs);
                    if (shotAt.Remove(keystroke.Character))
                    {
                        Thread.Sleep(1000);
                        Screenshot.Print(foreground, $"{strategy.Name} after {keystroke.Character}");
                    }
                }

                Thread.Sleep(2000);
            }

            if (options.Get("ime") is not null)
            {
                Console.WriteLine($"   after typing: {ExternalIme.Describe(foreground)}");
            }
            if (options.Get("shot-after") is not null)
            {
                Screenshot.Print(foreground, $"{strategy.Name} before saving");
            }

            LabSender.CtrlS();
            Thread.Sleep(4000);
            var saved = File.ReadAllText(file);
            KillAll(name);
            Thread.Sleep(2000);

            var received = string.Join('\n', saved.TrimStart('\uFEFF').Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n').Select(l => l.TrimEnd()));
            var expected = string.Join('\n', text.Split('\n').Select(l => l.TrimEnd()));
            if (received.TrimEnd('\n') == expected.TrimEnd('\n'))
            {
                Console.WriteLine("   PASS");
            }
            else
            {
                failures++;
                Console.WriteLine("   FAIL");
                Report(expected, received);
            }
        }

        return failures == 0 ? 0 : 1;
    }

    /// <summary>
    /// Waits until the app shows the file: a window titled with its name, or keyboard focus in a control of class
    /// <paramref name="editorClass"/>. Buttons named in <paramref name="dismiss"/> (first-run dialogs) are pressed.
    /// </summary>
    private static nint WaitForEditor(string processName, string fileName, string? editorClass, string[] dismiss, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        while (DateTime.UtcNow < deadline)
        {
            var ids = Process.GetProcessesByName(processName).Select(p => p.Id).ToHashSet();
            try
            {
                var focused = System.Windows.Automation.AutomationElement.FocusedElement;
                if (focused is not null && ids.Contains(focused.Current.ProcessId))
                {
                    var info = $"focus: {focused.Current.ControlType.ProgrammaticName} class={focused.Current.ClassName} name={focused.Current.Name}";
                    if (seen.Add(info))
                    {
                        Console.WriteLine($"   {info}");
                    }

                    if (editorClass is not null && focused.Current.ClassName == editorClass)
                    {
                        return Program.Native.GetForegroundWindow();
                    }
                }

                foreach (System.Windows.Automation.AutomationElement top in System.Windows.Automation.AutomationElement.RootElement.FindAll(
                    System.Windows.Automation.TreeScope.Children, System.Windows.Automation.Condition.TrueCondition))
                {
                    if (!ids.Contains(top.Current.ProcessId))
                    {
                        continue;
                    }

                    var title = top.Current.Name;
                    if (seen.Add("window: " + title))
                    {
                        Console.WriteLine($"   window: {title}");
                        foreach (System.Windows.Automation.AutomationElement control in top.FindAll(System.Windows.Automation.TreeScope.Descendants,
                            new System.Windows.Automation.OrCondition(
                                new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Button),
                                new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Hyperlink))))
                        {
                            Console.WriteLine($"     button: {control.Current.Name}");
                        }
                    }

                    if (editorClass is null && title.Contains(fileName, StringComparison.OrdinalIgnoreCase))
                    {
                        return new nint(top.Current.NativeWindowHandle);
                    }

                    foreach (System.Windows.Automation.AutomationElement button in top.FindAll(System.Windows.Automation.TreeScope.Descendants,
                        new System.Windows.Automation.OrCondition(
                            new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Button),
                            new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Hyperlink))))
                    {
                        var label = button.Current.Name;
                        if (dismiss.Any(d => d.Length > 0 && label.StartsWith(d, StringComparison.OrdinalIgnoreCase))
                            && button.TryGetCurrentPattern(System.Windows.Automation.InvokePattern.Pattern, out var invoke))
                        {
                            Console.WriteLine($"   pressing: {label}");
                            ((System.Windows.Automation.InvokePattern)invoke).Invoke();
                            seen.RemoveWhere(x => x.StartsWith("window: ", StringComparison.Ordinal));
                            break;
                        }
                    }
                }
            }
            catch (System.Windows.Automation.ElementNotAvailableException)
            {
                // A window closed while being inspected.
            }
            catch (InvalidOperationException)
            {
                // Likewise.
            }

            Thread.Sleep(1000);
        }

        return 0;
    }

    private static void KillAll(string processName)
    {
        foreach (var process in Process.GetProcessesByName(processName))
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // Already gone.
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // Not ours to stop.
            }
        }
    }

    private static void Report(string expected, string received)
    {
        var expectedLines = expected.Split('\n');
        var receivedLines = received.Split('\n');
        Console.WriteLine($"   lines: expected {expectedLines.Length}, received {receivedLines.Length}");
        for (var i = 0; i < Math.Max(expectedLines.Length, receivedLines.Length); i++)
        {
            var e = i < expectedLines.Length ? expectedLines[i] : "<none>";
            var r = i < receivedLines.Length ? receivedLines[i] : "<none>";
            if (e != r)
            {
                Console.WriteLine($"   - {i + 1,2} expected: {e}");
                Console.WriteLine($"   + {i + 1,2} received: {r}");
            }
        }
    }

    private static string? WaitForFile(string path, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }
            catch (IOException)
            {
                // Still being written.
            }

            Thread.Sleep(200);
        }

        return null;
    }
}

/// <summary>Sends keys differently from the product, to compare how targets treat them.</summary>
internal static unsafe class LabSender
{
    /// <summary>Text as Unicode (as the product does); keys with both the virtual key and the scan code.</summary>
    public static bool VirtualKeyAndScanCode(Keystroke keystroke)
    {
        if (keystroke.Kind != KeystrokeKind.Key || keystroke.Chord.Modifiers != KeyModifiers.None)
        {
            return Win32KeySender.Instance.Send(keystroke);
        }

        var events = stackalloc ClipTyper.Windows.Native.INPUT[2];
        events[0] = Key(keystroke.Chord.VirtualKey, keystroke.Chord.ScanCode, 0);
        events[1] = Key(keystroke.Chord.VirtualKey, keystroke.Chord.ScanCode, ClipTyper.Windows.Native.KEYBDINPUT.KEYEVENTF_KEYUP);
        return ClipTyper.Windows.Native.NativeMethods.SendInput(2, events, sizeof(ClipTyper.Windows.Native.INPUT)) == 2;
    }

    /// <summary>Text as Unicode packets sent while Ctrl is held (input methods leave Ctrl combinations alone).</summary>
    public static bool CtrlHeld(Keystroke keystroke)
    {
        if (keystroke.Kind != KeystrokeKind.Unicode)
        {
            return Win32KeySender.Instance.Send(keystroke);
        }

        Span<char> units = stackalloc char[2];
        var count = keystroke.Character.EncodeToUtf16(units);
        var events = stackalloc ClipTyper.Windows.Native.INPUT[6];
        var n = 0;
        events[n++] = Key(0x11, 0x1D, 0);
        for (var i = 0; i < count; i++)
        {
            events[n++] = Key(0, units[i], ClipTyper.Windows.Native.KEYBDINPUT.KEYEVENTF_UNICODE);
            events[n++] = Key(0, units[i], ClipTyper.Windows.Native.KEYBDINPUT.KEYEVENTF_UNICODE | ClipTyper.Windows.Native.KEYBDINPUT.KEYEVENTF_KEYUP);
        }

        events[n++] = Key(0x11, 0x1D, ClipTyper.Windows.Native.KEYBDINPUT.KEYEVENTF_KEYUP);
        return ClipTyper.Windows.Native.NativeMethods.SendInput((uint)n, events, sizeof(ClipTyper.Windows.Native.INPUT)) == n;
    }

    /// <summary>Like the product; after each Unicode packet, taps Shift twice (an input method's mode toggle).</summary>
    public static bool ShiftFlush(Keystroke keystroke) => SendThenTap(keystroke, 0x10, 0x2A, 2);

    /// <summary>Like the product; after each Unicode packet, taps Ctrl once.</summary>
    public static bool CtrlFlush(Keystroke keystroke) => SendThenTap(keystroke, 0x11, 0x1D, 1);

    private static bool SendThenTap(Keystroke keystroke, ushort virtualKey, ushort scan, int taps)
    {
        if (!Win32KeySender.Instance.Send(keystroke))
        {
            return false;
        }

        if (keystroke.Kind == KeystrokeKind.Unicode)
        {
            var events = stackalloc ClipTyper.Windows.Native.INPUT[2];
            for (var i = 0; i < taps; i++)
            {
                Thread.Sleep(15);
                events[0] = Key(virtualKey, scan, 0);
                events[1] = Key(virtualKey, scan, ClipTyper.Windows.Native.KEYBDINPUT.KEYEVENTF_KEYUP);
                ClipTyper.Windows.Native.NativeMethods.SendInput(2, events, sizeof(ClipTyper.Windows.Native.INPUT));
            }
        }

        return true;
    }

    public static void CtrlS()
    {
        var events = stackalloc ClipTyper.Windows.Native.INPUT[4];
        events[0] = Key(0x11, 0x1D, 0);
        events[1] = Key(0x53, 0x1F, 0);
        events[2] = Key(0x53, 0x1F, ClipTyper.Windows.Native.KEYBDINPUT.KEYEVENTF_KEYUP);
        events[3] = Key(0x11, 0x1D, ClipTyper.Windows.Native.KEYBDINPUT.KEYEVENTF_KEYUP);
        ClipTyper.Windows.Native.NativeMethods.SendInput(4, events, sizeof(ClipTyper.Windows.Native.INPUT));
    }

    private static ClipTyper.Windows.Native.INPUT Key(ushort virtualKey, ushort scan, uint flags) => new()
    {
        type = ClipTyper.Windows.Native.INPUT.INPUT_KEYBOARD,
        u = new ClipTyper.Windows.Native.InputUnion
        {
            ki = new ClipTyper.Windows.Native.KEYBDINPUT { wVk = virtualKey, wScan = scan, dwFlags = flags, dwExtraInfo = Win32KeySender.ExtraInfoTag },
        },
    };
}
