namespace DesktopKit.Presentation.Resources;

/// <summary>
/// Icons by name: characters of Segoe Fluent Icons (Windows 11), which Segoe MDL2 Assets (Windows 10) has at the same code
/// points. View models name them for pages, views bind to them with <c>{x:Bind}</c>, which takes properties rather than
/// constants.
/// </summary>
public static class Glyphs
{
    public static string Back => "\uE72B";
    public static string Settings => "\uE713";
    public static string Info => "\uE946";
    public static string Home => "\uE80F";
    public static string Edit => "\uE70F";
    public static string OpenLink => "\uE8A7";
    public static string Paste => "\uE77F";
    public static string Send => "\uE724";
    public static string Stop => "\uE71A";
    public static string Play => "\uE768";
    public static string Pause => "\uE769";
    public static string Close => "\uE711";

    /// <summary>The app's window, from a place outside it.</summary>
    public static string OpenWindow => "\uE78B";

    /// <summary>Ends the app, where closing something else would only go back.</summary>
    public static string Exit => "\uE7E8";

    public static string Keyboard => "\uE765";
    public static string Completed => "\uE73E";

    /// <summary>Settings of how the app looks and starts.</summary>
    public static string Desktop => "\uE7F4";

    /// <summary>Settings of timing.</summary>
    public static string Timer => "\uE916";

    /// <summary>Settings that change text before it is used.</summary>
    public static string TextClean => "\uE75C";

    /// <summary>Settings of how text is entered, and a place to enter some.</summary>
    public static string TextInput => "\uE8D2";

    /// <summary>The source code of the app.</summary>
    public static string Code => "\uE943";

    /// <summary>The licenses of the app and of what is inside it.</summary>
    public static string Certificate => "\uEB95";

    /// <summary>The filled form of an icon, for a button that is on; the icon itself where the fonts have none.</summary>
    public static string Filled(string glyph) =>
        glyph == Settings ? "\uF8B0"
        : glyph == Info ? "\uF167"
        : glyph;
}
