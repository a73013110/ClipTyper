using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Input;

namespace ClipTyper.InputLab;

/// <summary>Puts the target's text box into a Chinese input method, so the lab can see how it treats injected input.</summary>
internal static class Ime
{
    // Microsoft Bopomofo (zh-TW).
    private static readonly Guid BopomofoClsid = new("B115690A-EA02-48D5-A231-E3578D2FDF80");
    private static readonly Guid BopomofoProfile = new("B2F9C502-1742-11D4-9790-0080C882687E");

    public static string Activate(TextBox box, string mode)
    {
        string activation;
        try
        {
            var instance = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("33C53A50-F456-4884-B049-85FD643ECFED"))!)!;
            var clsid = BopomofoClsid;
            var profile = BopomofoProfile;
            // A user who never added Bopomofo (such as the Remote Desktop lab user) needs it enabled first.
            var enabled = ((ITfInputProcessorProfiles)instance).EnableLanguageProfile(ref clsid, 0x0404, ref profile, 1);
            var hr = ((ITfInputProcessorProfileMgr)instance).ActivateProfile(1 /* TF_PROFILETYPE_INPUTPROCESSOR */, 0x0404, ref clsid, ref profile, 0, 0x10000000 /* TF_IPPMF_FORPROCESS */);
            activation = $"EnableLanguageProfile hr=0x{enabled:x8}, ActivateProfile hr=0x{hr:x8}";
        }
        catch (Exception e)
        {
            activation = $"ActivateProfile threw {e.GetType().Name}: {e.Message}";
        }

        var conversion = mode switch
        {
            "native" => ImeConversionModeValues.Native,
            "native-full" => ImeConversionModeValues.Native | ImeConversionModeValues.FullShape,
            "alpha-full" => ImeConversionModeValues.Alphanumeric | ImeConversionModeValues.FullShape,
            _ => ImeConversionModeValues.Alphanumeric,
        };
        InputMethod.SetIsInputMethodEnabled(box, true);
        InputMethod.SetPreferredImeState(box, InputMethodState.On);
        InputMethod.SetPreferredImeConversionMode(box, conversion);
        InputMethod.Current.ImeState = InputMethodState.On;
        InputMethod.Current.ImeConversionMode = conversion;

        return $"{activation}; {Describe()}";
    }

    public static string Describe() =>
        $"language={InputLanguageManager.Current.CurrentInputLanguage?.Name ?? "?"}, state={InputMethod.Current.ImeState}, conversion={InputMethod.Current.ImeConversionMode}, sentence={InputMethod.Current.ImeSentenceMode}";

    /// <summary>Records every composition event the text box sees, with the text after it.</summary>
    public static void Trace(TextBox box, Action<string> log)
    {
        TextCompositionManager.AddPreviewTextInputStartHandler(box, (_, e) => log($"start composition='{Escape(e.TextComposition.CompositionText)}' text='{Escape(e.Text)}'"));
        TextCompositionManager.AddPreviewTextInputUpdateHandler(box, (_, e) => log($"update composition='{Escape(e.TextComposition.CompositionText)}' text='{Escape(e.Text)}'"));
        TextCompositionManager.AddPreviewTextInputHandler(box, (_, e) => log($"input text='{Escape(e.Text)}' composition='{Escape(e.TextComposition.CompositionText)}'"));
        box.PreviewKeyDown += (_, e) => log($"keydown key={e.Key} system={e.SystemKey} ime={e.ImeProcessedKey} packet={(e.Key == Key.None ? "?" : string.Empty)}");
        box.TextChanged += (_, _) => log($"text='{Escape(box.Text)}'");
    }

    private static string Escape(string? text) =>
        string.Concat((text ?? string.Empty).Select(c => c switch
        {
            '\r' => "\\r",
            '\n' => "\\n",
            '\t' => "\\t",
            _ => c.ToString(CultureInfo.InvariantCulture),
        }));

    [ComImport]
    [Guid("1F02B6C5-7842-4EE6-8A0B-9A24183A95CA")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITfInputProcessorProfiles
    {
        // Slots before EnableLanguageProfile, in vtable order; never called.
        void Register();
        void Unregister();
        void AddLanguageProfile();
        void RemoveLanguageProfile();
        void EnumInputProcessorInfo();
        void GetDefaultLanguageProfile();
        void SetDefaultLanguageProfile();
        void ActivateLanguageProfile();
        void GetActiveLanguageProfile();
        void GetLanguageProfileDescription();
        void GetCurrentLanguage();
        void ChangeCurrentLanguage();
        void GetLanguageList();
        void EnumLanguageProfiles();

        [PreserveSig]
        int EnableLanguageProfile(ref Guid clsid, ushort langId, ref Guid profile, int enable);
    }

    [ComImport]
    [Guid("71c6e74c-0f28-11d8-a82a-00065b84435c")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITfInputProcessorProfileMgr
    {
        [PreserveSig]
        int ActivateProfile(uint profileType, ushort langId, ref Guid clsid, ref Guid profile, nint hkl, uint flags);
    }
}

/// <summary>Switches another process's window to Microsoft Bopomofo, the way the language bar does.</summary>
internal static partial class ExternalIme
{
    public static string Apply(nint window, string mode)
    {
        PostMessageW(window, 0x0050 /* WM_INPUTLANGCHANGEREQUEST */, 0, 0x04040404);
        Thread.Sleep(1500);
        var focus = FocusOf(window);
        var imeWindow = ImmGetDefaultIMEWnd(focus);
        var conversion = mode switch
        {
            "native" => 0x1,
            "native-full" => 0x9,
            "alpha-full" => 0x8,
            _ => 0x0,
        };
        SendMessageW(imeWindow, 0x0283 /* WM_IME_CONTROL */, 0x0006 /* IMC_SETOPENSTATUS */, 1);
        SendMessageW(imeWindow, 0x0283, 0x0002 /* IMC_SETCONVERSIONMODE */, conversion);
        Thread.Sleep(500);
        return Describe(window);
    }

    public static string Describe(nint window)
    {
        var focus = FocusOf(window);
        var imeWindow = ImmGetDefaultIMEWnd(focus);
        var open = SendMessageW(imeWindow, 0x0283, 0x0005 /* IMC_GETOPENSTATUS */, 0);
        var conversion = SendMessageW(imeWindow, 0x0283, 0x0001 /* IMC_GETCONVERSIONMODE */, 0);
        return $"focus={focus:x}, layout={Program.LayoutOf(focus)}, imeWindow={imeWindow:x}, open={open}, conversion=0x{conversion:x}";
    }

    private static nint FocusOf(nint window)
    {
        var thread = ClipTyper.Windows.Native.NativeMethods.GetWindowThreadProcessId(window, out _);
        var info = new GuiThreadInfo { Size = Marshal.SizeOf<GuiThreadInfo>() };
        return GetGUIThreadInfo(thread, ref info) && info.Focus != 0 ? info.Focus : window;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThreadInfo
    {
        public int Size;
        public int Flags;
        public nint Active;
        public nint Focus;
        public nint Capture;
        public nint MenuOwner;
        public nint MoveSize;
        public nint Caret;
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo info);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessageW(nint window, uint message, nint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    private static partial nint SendMessageW(nint window, uint message, nint wParam, nint lParam);

    [LibraryImport("imm32.dll")]
    private static partial nint ImmGetDefaultIMEWnd(nint window);
}
