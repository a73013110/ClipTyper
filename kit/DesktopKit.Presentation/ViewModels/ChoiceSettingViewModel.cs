using CommunityToolkit.Mvvm.ComponentModel;

namespace DesktopKit.Presentation.ViewModels;

/// <summary>One of a few values a setting offers: a short title for the switch and, if needed, a sentence on when to use it.</summary>
public sealed record ChoiceOption<T>(T Value, string Title, string? Description = null);

/// <summary>A setting on a settings page that is one of a few values, for a control that shows them side by side.</summary>
public sealed class ChoiceSettingViewModel<T> : ObservableObject
{
    private readonly IReadOnlyList<ChoiceOption<T>> _options;
    private readonly Func<T> _read;
    private readonly Action<T> _write;

    /// <param name="options">In the order they are shown; one for each value the setting can have.</param>
    /// <param name="read">Reads the value from the settings.</param>
    /// <param name="write">Changes it in the settings.</param>
    public ChoiceSettingViewModel(IReadOnlyList<ChoiceOption<T>> options, Func<T> read, Action<T> write)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _read = read ?? throw new ArgumentNullException(nameof(read));
        _write = write ?? throw new ArgumentNullException(nameof(write));
        Titles = [.. options.Select(option => option.Title)];
    }

    public IReadOnlyList<string> Titles { get; }

    public int SelectedIndex
    {
        get => _options.TakeWhile(option => !EqualityComparer<T>.Default.Equals(option.Value, _read())).Count();
        set
        {
            if (value != SelectedIndex)
            {
                _write(_options[value].Value);
            }
        }
    }

    /// <summary>When to use the selected value.</summary>
    public string? Description => _options[SelectedIndex].Description;

    /// <summary>Call when the settings have changed.</summary>
    internal void Refresh() => OnPropertyChanged(string.Empty);
}
