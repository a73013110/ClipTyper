using ClipTyper.Core.Input;
using DesktopKit.Core.Settings.Serialization;

namespace ClipTyper.Core.Settings.Serialization;

/// <summary>Earlier versions also saved "Auto" and "UnicodeOnly", now the default, and "KeyboardOnly".</summary>
public sealed class InputModeJsonConverter : TolerantEnumJsonConverter<InputMode>
{
    protected override InputMode Parse(string name) =>
        string.Equals(name, "KeyboardOnly", StringComparison.OrdinalIgnoreCase) ? InputMode.Keyboard : base.Parse(name);
}
