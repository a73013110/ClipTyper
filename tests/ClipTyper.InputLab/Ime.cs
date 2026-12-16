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
            var manager = (ITfInputProcessorProfileMgr)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("33C53A50-F456-4884-B049-85FD643ECFED"))!)!;
            var clsid = BopomofoClsid;
            var profile = BopomofoProfile;
            var hr = manager.ActivateProfile(1 /* TF_PROFILETYPE_INPUTPROCESSOR */, 0x0404, ref clsid, ref profile, 0, 0x10000000 /* TF_IPPMF_FORPROCESS */);
            activation = $"ActivateProfile hr=0x{hr:x8}";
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
    [Guid("71c6e74c-0f28-11d8-a82a-00065b84435c")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITfInputProcessorProfileMgr
    {
        [PreserveSig]
        int ActivateProfile(uint profileType, ushort langId, ref Guid clsid, ref Guid profile, nint hkl, uint flags);
    }
}
