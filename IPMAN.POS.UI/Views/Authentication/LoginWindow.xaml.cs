using IPMAN.POS.UI.Views.Dashboard;
using IPMAN.Application.Services;
using System.Windows;

namespace IPMAN.POS.UI.Views;

public partial class LoginWindow : Window
{
    private readonly IAuthenticationService _authenticationService;
    private readonly DashboardWindow _dashboardWindow;

    public LoginWindow(
        IAuthenticationService authenticationService,
        DashboardWindow dashboardWindow)
    {
        InitializeComponent();

        _authenticationService = authenticationService;
        _dashboardWindow = dashboardWindow;
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = "";

        string username = UsernameTextBox.Text.Trim();
        string password = PasswordBox.Password;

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

        _dashboardWindow.Show();
        Close();
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.Application.Current.Shutdown();
    }
}