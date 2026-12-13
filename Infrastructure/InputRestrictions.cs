using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace учёт_склада.Infrastructure;

/// присоединяемое свойство пропускает в TextBox только цифры
/// в xaml пишется infra:InputRestrictions.DigitsOnly="True"
public static class InputRestrictions
{
    public static readonly DependencyProperty DigitsOnlyProperty = DependencyProperty.RegisterAttached(
        "DigitsOnly",
        typeof(bool),
        typeof(InputRestrictions),
        new PropertyMetadata(false, OnDigitsOnlyChanged));

    public static void SetDigitsOnly(DependencyObject element, bool value)
        => element.SetValue(DigitsOnlyProperty, value);

    public static bool GetDigitsOnly(DependencyObject element)
        => (bool)element.GetValue(DigitsOnlyProperty);

    private static void OnDigitsOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox textBox)
        {
            return;
        }

        if (e.NewValue is true)
        {
            textBox.PreviewTextInput += OnPreviewTextInput;
            DataObject.AddPastingHandler(textBox, OnPasting);
        }
        else
        {
            textBox.PreviewTextInput -= OnPreviewTextInput;
            DataObject.RemovePastingHandler(textBox, OnPasting);
        }
    }

    private static void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
        => e.Handled = !e.Text.All(char.IsDigit);

    private static void OnPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.DataObject.GetDataPresent(typeof(string)))
        {
            e.CancelCommand();
            return;
        }

        var text = e.DataObject.GetData(typeof(string)) as string ?? string.Empty;
        if (text.Any(c => !char.IsDigit(c)))
        {
            e.CancelCommand();
        }
    }
}
