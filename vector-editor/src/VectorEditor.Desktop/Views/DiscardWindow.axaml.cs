using Avalonia.Controls;
using Avalonia.Interactivity;

namespace VectorEditor.Desktop.Views;

public partial class DiscardWindow : Window
{
    public DiscardWindow() => InitializeComponent();

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
    private void Discard_Click(object? sender, RoutedEventArgs e) => Close((bool?)false);
    private void Save_Click(object? sender, RoutedEventArgs e) => Close((bool?)true);
}
