namespace DesktopKit.Core.Input;

/// <summary>A key pressed together with modifiers, as recorded from the keyboard (e.g. for a new global hotkey).</summary>
/// <param name="Modifiers">Modifiers held while the key was pressed.</param>
/// <param name="VirtualKey">Windows virtual-key code of the key.</param>
public readonly record struct KeyCombination(KeyModifiers Modifiers, ushort VirtualKey);
