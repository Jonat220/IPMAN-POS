using IPMAN.Application.Services;
using IPMAN.POS.UI.Views.Dashboard;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace IPMAN.POS.UI.Views;

public partial class LoginWindow : Window
{
    private readonly IAuthenticationService _authenticationService;

    public LoginWindow(IAuthenticationService authenticationService)
    {
        InitializeComponent();

        _authenticationService = authenticationService;
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = "";

        string username = UsernameTextBox.Text.Trim();
        string password = ShowPasswordCheckBox.IsChecked == true
            ? PasswordTextBox.Text
            : PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            ErrorTextBlock.Text = "Please enter your username and password.";
            return;
        }

        bool success = await _authenticationService.LoginAsync(username, password);

        if (!success)
        {
            ErrorTextBlock.Text = "Invalid username or password.";
            return;
        }

        var dashboardWindow = App.AppHost.Services
            .GetRequiredService<DashboardWindow>();

        dashboardWindow.Show();
        Close();
    }

    private void ShowPasswordCheckBox_Checked(object sender, RoutedEventArgs e)
    {
        PasswordTextBox.Text = PasswordBox.Password;
        PasswordBox.Visibility = Visibility.Collapsed;
        PasswordTextBox.Visibility = Visibility.Visible;
        PasswordTextBox.Focus();
    }

    private void ShowPasswordCheckBox_Unchecked(object sender, RoutedEventArgs e)
    {
        PasswordBox.Password = PasswordTextBox.Text;
        PasswordTextBox.Visibility = Visibility.Collapsed;
        PasswordBox.Visibility = Visibility.Visible;
        PasswordBox.Focus();
    }

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        PasswordTextBox.Text = PasswordBox.Password;
    }

    private void PasswordTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        PasswordBox.Password = PasswordTextBox.Text;
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.Application.Current.Shutdown();
    }
}