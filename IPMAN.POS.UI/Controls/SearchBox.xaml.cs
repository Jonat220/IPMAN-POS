using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;


namespace IPMAN.POS.UI.Controls;

public partial class SearchBox : UserControl
{
    public SearchBox()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(SearchBox),
            new PropertyMetadata("Search..."));

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public string Text
    {
        get => InputTextBox.Text;
        set => InputTextBox.Text = value;
    }

    public event TextChangedEventHandler? SearchTextChanged;

    public event RoutedEventHandler? SearchRequested;

    private void InputTextBox_TextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        PlaceholderTextBlock.Visibility =
            string.IsNullOrEmpty(InputTextBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;

        SearchTextChanged?.Invoke(this, e);
    }

    private void SearchButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        SearchRequested?.Invoke(this, e);
    }

    private void InputTextBox_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        SearchRequested?.Invoke(this, new RoutedEventArgs());
        e.Handled = true;
    }

    public void Clear()
    {
        InputTextBox.Clear();
    }

    public void FocusSearch()
    {
        InputTextBox.Focus();
    }
}