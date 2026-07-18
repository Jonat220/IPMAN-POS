using System.Reflection;
using System.Windows;

namespace IPMAN.POS.UI.Views.About;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();

        LoadVersion();
    }

    private void LoadVersion()
    {
        Version? version =
            Assembly.GetExecutingAssembly().GetName().Version;

        VersionTextBlock.Text =
            version == null
                ? "1.0.0"
                : $"{version.Major}.{version.Minor}.{version.Build}";
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}