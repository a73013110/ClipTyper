using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.UI.Controls;

/// <summary>
/// A whole number with its unit in the field, such as "15 ms". Arrow keys and the spin buttons step it; what is not a number goes
/// back to the value before. <see cref="Value"/> changes once the user is done, with Enter or by leaving the field, so a
/// binding can go both ways to an <see cref="int"/>.
/// </summary>
[TemplatePart(Name = BoxPart, Type = typeof(NumberBox))]
public partial class NumberField : Control
{
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(int), typeof(NumberField), new PropertyMetadata(0, OnValueChanged));

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(int), typeof(NumberField), new PropertyMetadata(0, OnRangeChanged));

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(int), typeof(NumberField), new PropertyMetadata(int.MaxValue, OnRangeChanged));

    /// <summary>The unit, such as "ms".</summary>
    public static readonly DependencyProperty SuffixProperty =
        DependencyProperty.Register(nameof(Suffix), typeof(string), typeof(NumberField), new PropertyMetadata(null, OnSuffixChanged));

    private const string BoxPart = "PART_Box";

    private NumberBox? _box;

    public NumberField()
    {
        DefaultStyleKey = typeof(NumberField);

        // What SettingRow names the field goes to the box inside, which has the focus.
        _ = RegisterPropertyChangedCallback(AutomationProperties.NameProperty, (_, _) => Describe());
        _ = RegisterPropertyChangedCallback(AutomationProperties.HelpTextProperty, (_, _) => Describe());
    }

    public int Value
    {
        get => (int)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public int Minimum
    {
        get => (int)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public int Maximum
    {
        get => (int)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public string? Suffix
    {
        get => (string?)GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        _box?.ValueChanged -= OnBoxValueChanged;
        base.OnApplyTemplate();
        _box = GetTemplateChild(BoxPart) as NumberBox;
        if (_box is not null)
        {
            _box.NumberFormatter = new UnitNumberFormatter(Suffix);
            _box.Minimum = Minimum;
            _box.Maximum = Maximum;
            _box.Value = Value;
            _box.ValueChanged += OnBoxValueChanged;
            Describe();
        }
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var field = (NumberField)d;
        if (field._box is { } box && box.Value != field.Value)
        {
            box.Value = field.Value;
        }
    }

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var field = (NumberField)d;
        if (field._box is { } box)
        {
            box.Minimum = field.Minimum;
            box.Maximum = field.Maximum;
        }
    }

    private static void OnSuffixChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((NumberField)d)._box?.NumberFormatter = new UnitNumberFormatter((string?)e.NewValue);

    private void OnBoxValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (double.IsNaN(args.NewValue))
        {
            sender.Value = Value; // Emptied: keep the value there was.
            return;
        }

        var value = (int)Math.Clamp(Math.Round(args.NewValue), Minimum, Maximum);
        Value = value;
        if (sender.Value != Value)
        {
            sender.Value = Value; // A fraction, or what the owner made of the value.
        }
    }

    private void Describe()
    {
        if (_box is not null)
        {
            AutomationProperties.SetName(_box, AutomationProperties.GetName(this));
            AutomationProperties.SetHelpText(_box, AutomationProperties.GetHelpText(this));
        }
    }
}
