using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClipTyper.Core.Input;

namespace ClipTyper.Core.Settings;

/// <summary>A global hotkey such as <c>Ctrl+Shift+V</c>, stored as modifiers plus a Windows virtual-key code.</summary>
[JsonConverter(typeof(HotkeyJsonConverter))]
public readonly record struct Hotkey
{
    private const ushort VkF1 = 0x70;
    private const ushort VkF24 = 0x87;

    private static readonly (KeyModifiers Modifier, string Name)[] ModifierNames =
    [
        (KeyModifiers.Control, "Ctrl"),
        (KeyModifiers.Alt, "Alt"),
        (KeyModifiers.Shift, "Shift"),
        (KeyModifiers.Windows, "Win"),
    ];

    private static readonly Dictionary<string, KeyModifiers> ModifierAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ctrl"] = KeyModifiers.Control,
        ["Control"] = KeyModifiers.Control,
        ["Alt"] = KeyModifiers.Alt,
        ["Shift"] = KeyModifiers.Shift,
        ["Win"] = KeyModifiers.Windows,
        ["Windows"] = KeyModifiers.Windows,
    };

    private static readonly Dictionary<ushort, string> KeyNames = BuildKeyNames();
    private static readonly Dictionary<string, ushort> KeysByName =
        KeyNames.ToDictionary(pair => pair.Value, pair => pair.Key, StringComparer.OrdinalIgnoreCase);

    private Hotkey(KeyModifiers modifiers, ushort virtualKey)
    {
        Modifiers = modifiers;
        VirtualKey = virtualKey;
    }

    public static Hotkey Default { get; } = new(KeyModifiers.Control | KeyModifiers.Shift, 'V');

    public KeyModifiers Modifiers { get; }

    public ushort VirtualKey { get; }

    /// <summary><see langword="false"/> only for <c>default(Hotkey)</c>.</summary>
    public bool IsValid => VirtualKey != 0;

    /// <summary>
    /// Creates a hotkey from a supported key (A-Z, 0-9, F1-F24, Space, Insert, Pause). Every key except
    /// F1-F24 needs Ctrl, Alt or Win, so the hotkey never swallows ordinary typing.
    /// </summary>
    public static bool TryCreate(KeyModifiers modifiers, ushort virtualKey, out Hotkey hotkey)
    {
        hotkey = default;
        var isFunctionKey = virtualKey is >= VkF1 and <= VkF24;
        var hasCommandModifier = (modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Windows)) != 0;
        if (!KeyNames.ContainsKey(virtualKey) || (!isFunctionKey && !hasCommandModifier))
        {
            return false;
        }

        hotkey = new Hotkey(modifiers, virtualKey);
        return true;
    }

    public static bool TryParse([NotNullWhen(true)] string? text, out Hotkey hotkey)
    {
        hotkey = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || !KeysByName.TryGetValue(parts[^1], out var virtualKey))
        {
            return false;
        }

        var modifiers = KeyModifiers.None;
        foreach (var part in parts.AsSpan(0, parts.Length - 1))
        {
            if (!ModifierAliases.TryGetValue(part, out var modifier) || (modifiers & modifier) != 0)
            {
                return false;
            }

            modifiers |= modifier;
        }

        return TryCreate(modifiers, virtualKey, out hotkey);
    }

    /// <summary>The keys to press, modifiers first in a fixed order, e.g. <c>["Ctrl", "Shift", "V"]</c>; empty when invalid.</summary>
    public IReadOnlyList<string> GetKeyLabels()
    {
        if (!IsValid)
        {
            return [];
        }

        var labels = new List<string>(ModifierNames.Length + 1);
        foreach (var (modifier, name) in ModifierNames)
        {
            if ((Modifiers & modifier) != 0)
            {
                labels.Add(name);
            }
        }

        labels.Add(KeyNames[VirtualKey]);
        return labels;
    }

    public override string ToString() => string.Join('+', GetKeyLabels());

    private static Dictionary<ushort, string> BuildKeyNames()
    {
        var names = new Dictionary<ushort, string>
        {
            [0x20] = "Space",
            [0x2D] = "Insert",
            [0x13] = "Pause",
        };

        for (var c = 'A'; c <= 'Z'; c++)
        {
            names[c] = c.ToString();
        }

        for (var c = '0'; c <= '9'; c++)
        {
            names[c] = c.ToString();
        }

        for (ushort vk = VkF1; vk <= VkF24; vk++)
        {
            names[vk] = $"F{vk - VkF1 + 1}";
        }

        return names;
    }
}

internal sealed class HotkeyJsonConverter : JsonConverter<Hotkey>
{
    public override Hotkey Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Hotkey.TryParse(reader.GetString(), out var hotkey)
            ? hotkey
            : throw new JsonException($"Invalid hotkey '{reader.GetString()}'.");

    public override void Write(Utf8JsonWriter writer, Hotkey value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
