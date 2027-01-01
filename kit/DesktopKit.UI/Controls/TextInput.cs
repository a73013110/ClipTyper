using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Windows.UI.Core;

namespace DesktopKit.UI.Controls;

/// <summary>
/// What a <see cref="TextBox"/> lacks for code. <c>ui:TextInput.AcceptsTab="True"</c> has the Tab key put a tab in the text,
/// as in an editor, where it would move the focus on; Shift+Tab still goes back, and the text keeps its undo.
/// </summary>
public static class TextInput
{
    public static readonly DependencyProperty AcceptsTabProperty =
        DependencyProperty.RegisterAttached("AcceptsTab", typeof(bool), typeof(TextInput), new PropertyMetadata(false, OnAcceptsTabChanged));

    public static bool GetAcceptsTab(TextBox textBox) => (bool)(textBox ?? throw new ArgumentNullException(nameof(textBox))).GetValue(AcceptsTabProperty);

    public static void SetAcceptsTab(TextBox textBox, bool value) =>
        (textBox ?? throw new ArgumentNullException(nameof(textBox))).SetValue(AcceptsTabProperty, value);

    private static void OnAcceptsTabChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox textBox)
        {
            return;
        }

        textBox.PreviewKeyDown -= OnPreviewKeyDown;
        if ((bool)e.NewValue)
        {
            textBox.PreviewKeyDown += OnPreviewKeyDown;
        }
    }

    private static void OnPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Tab || sender is not TextBox { IsReadOnly: false } textBox || IsDown(VirtualKey.Shift)
            || IsDown(VirtualKey.Control) || IsDown(VirtualKey.Menu))
        {
            return;
        }

        var start = textBox.SelectionStart;
        textBox.SelectedText = "\t";
        textBox.Select(start + 1, 0);
        e.Handled = true;
    }

    private static bool IsDown(VirtualKey key) =>
        InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
}
