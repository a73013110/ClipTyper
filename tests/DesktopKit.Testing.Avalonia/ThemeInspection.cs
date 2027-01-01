using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using DesktopKit.UI.Theming;

namespace DesktopKit.Testing.Avalonia;

/// <summary>
/// XAML is only checked when it is used: a resource that is missing or a part a style names that the template lacks shows
/// at run time. So this puts a control under every control theme of some styles, in every theme and state.
/// </summary>
public static class ThemeInspection
{
    /// <summary>The states that styles react to.</summary>
    private static readonly string[] States = [":pointerover", ":pressed", ":checked", ":selected", ":focus", ":focus-visible", ":disabled", ":recording"];

    /// <summary>Call on the UI thread (<see cref="UiThread.Run(Action)"/>), in an app that has the styles.</summary>
    /// <returns>One line for each thing that is wrong, and how many control themes there were.</returns>
    public static (IReadOnlyList<string> Problems, int Themes) Inspect(IStyle styles)
    {
        ArgumentNullException.ThrowIfNull(styles);
        var problems = new List<string>();
        using var errors = new LogErrors();
        var themes = new ThemeManager(Application.Current!);
        var host = new StackPanel();
        var window = new Window { Width = 800, Height = 600, Content = host };
        window.Show();
        var controlThemes = ControlThemes(styles).ToList();

        foreach (var theme in Enum.GetValues<AppTheme>())
        {
            themes.RequestedTheme = theme;
            foreach (var controlTheme in controlThemes)
            {
                try
                {
                    var control = (Control)Activator.CreateInstance(controlTheme.TargetType!)!;
                    control.Theme = controlTheme;
                    host.Children.Add(control);
                    UiThread.Settle();
                    foreach (var state in States)
                    {
                        ((IPseudoClasses)control.Classes).Add(state);
                        UiThread.Settle();
                        ((IPseudoClasses)control.Classes).Remove(state);
                    }
                }
                catch (Exception ex)
                {
                    problems.Add($"{Describe(controlTheme)} ({theme}): {ex.Message}");
                }
                finally
                {
                    host.Children.Clear();
                }
            }
        }

        window.Close();
        problems.AddRange(errors.Messages);
        return (problems, controlThemes.Count);
    }

    private static string Describe(ControlTheme theme) => theme.TargetType?.Name ?? "?";

    /// <summary>
    /// The control themes of controls that can stand alone, in the resources of the styles and all they include; not those of
    /// the styles within, such as a theme they build on, which has its own tests.
    /// </summary>
    private static IEnumerable<ControlTheme> ControlThemes(IStyle style) =>
        (style is IResourceProvider provider ? Resources(provider) : []).OfType<ControlTheme>().Distinct()
            .Where(theme => theme.TargetType is { IsAbstract: false } type && type.IsAssignableTo(typeof(Control))
                && !type.IsAssignableTo(typeof(TopLevel)) && type.GetConstructor(Type.EmptyTypes) is not null);

    private static IEnumerable<object?> Resources(IResourceProvider provider) => provider switch
    {
        Styles styles => Resources(styles.Resources),
        // The indexer, as values can wait to be made until they are first asked for.
        IResourceDictionary dictionary => dictionary.Keys.Select(key => dictionary[key])
            .Concat(dictionary.MergedDictionaries.SelectMany(Resources))
            .Concat(dictionary.ThemeDictionaries.Values.SelectMany(Resources)),
        ResourceInclude include => include.Loaded is { } loaded ? Resources(loaded) : [],
        _ => [],
    };
}
