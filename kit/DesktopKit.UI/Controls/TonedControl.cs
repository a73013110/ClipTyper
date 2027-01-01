using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.UI.Controls;

/// <summary>What a small sign says by its color; the words beside it say the same.</summary>
public enum Tone
{
    /// <summary>Nothing in particular.</summary>
    Neutral,

    /// <summary>In the accent color: what the app is about, or works on now.</summary>
    Accent,

    /// <summary>Went well.</summary>
    Success,

    /// <summary>Stopped or failed.</summary>
    Critical,
}

/// <summary>A control whose template has a visual state for each tone, named like it.</summary>
[TemplateVisualState(GroupName = "ToneStates", Name = nameof(Tone.Neutral))]
[TemplateVisualState(GroupName = "ToneStates", Name = nameof(Tone.Accent))]
[TemplateVisualState(GroupName = "ToneStates", Name = nameof(Tone.Success))]
[TemplateVisualState(GroupName = "ToneStates", Name = nameof(Tone.Critical))]
public abstract partial class TonedControl : Control
{
    public static readonly DependencyProperty ToneProperty =
        DependencyProperty.Register(nameof(Tone), typeof(Tone), typeof(TonedControl), new PropertyMetadata(Tone.Neutral, OnToneChanged));

    protected TonedControl() => IsTabStop = false;

    public Tone Tone
    {
        get => (Tone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ShowTone();
    }

    private static void OnToneChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((TonedControl)d).ShowTone();

    private void ShowTone() => _ = VisualStateManager.GoToState(this, Tone.ToString(), false);
}
