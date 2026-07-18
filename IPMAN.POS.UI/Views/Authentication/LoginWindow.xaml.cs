using IPMAN.Application.Services;
using IPMAN.POS.UI.Utilities;
using IPMAN.POS.UI.Views.Dashboard;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace IPMAN.POS.UI.Views;

public partial class LoginWindow : Window
{
    private readonly IAuthenticationService
        _authenticationService;

    private bool _isUpdatingPassword;
    private bool _isSigningIn;

    public LoginWindow(
        IAuthenticationService authenticationService)
    {
        InitializeComponent();

        _authenticationService =
            authenticationService;

        LoadVersion();

        Loaded += LoginWindow_Loaded;
    }

    private void LoginWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= LoginWindow_Loaded;

        UsernameTextBox.Focus();
    }

    private void LoadVersion()
    {
        Version? version =
            Assembly
                .GetExecutingAssembly()
                .GetName()
                .Version;

        VersionTextBlock.Text =
            version == null
                ? "Version 1.0.0"
                : $"Version {version.Major}." +
                  $"{version.Minor}." +
                  $"{version.Build}";
    }

    private async void LoginButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isSigningIn)
            return;

        ErrorTextBlock.Text =
            string.Empty;

        string username =
            UsernameTextBox.Text.Trim();

        string password =
            ShowPasswordToggleButton.IsChecked == true
                ? PasswordTextBox.Text
                : PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(username))
        {
            ErrorTextBlock.Text =
                "Please enter your username.";

            UsernameTextBox.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            ErrorTextBlock.Text =
                "Please enter your password.";

            FocusPasswordInput();
            return;
        }

        try
        {
            SetLoginState(true);

            bool success =
                await _authenticationService
                    .LoginAsync(
                        username,
                        password);

            if (!success)
            {
                ErrorTextBlock.Text =
                    "Invalid username or password.";

                PasswordBox.Clear();
                PasswordTextBox.Clear();

                FocusPasswordInput();
                return;
            }

            var dashboardWindow =
    ScopedWindow.Create<DashboardWindow>(
        App.AppHost.Services);

            System.Windows.Application
                .Current.MainWindow =
                dashboardWindow;

            dashboardWindow.Show();

            Close();
        }
        catch (Exception ex)
        {
            ErrorLogger.Log(
                ex,
                "User login");

            ErrorTextBlock.Text =
                "ShopMaster could not sign you in. " +
                "Please verify the database connection " +
                "and try again.";
        }
        finally
        {
            SetLoginState(false);
        }
    }

    private void SetLoginState(
        bool isSigningIn)
    {
        _isSigningIn =
            isSigningIn;

        LoginButton.IsEnabled =
            !isSigningIn;

        ExitButton.IsEnabled =
            !isSigningIn;

        UsernameTextBox.IsEnabled =
            !isSigningIn;

        PasswordBox.IsEnabled =
            !isSigningIn;

        PasswordTextBox.IsEnabled =
            !isSigningIn;

        ShowPasswordToggleButton.IsEnabled =
            !isSigningIn;

        Mouse.OverrideCursor =
            isSigningIn
                ? Cursors.Wait
                : null;

        if (isSigningIn)
        {
            ErrorTextBlock.Text =
                "Signing in...";
        }
    }

    private void FocusPasswordInput()
    {
        if (ShowPasswordToggleButton.IsChecked == true)
        {
            PasswordTextBox.Focus();
            PasswordTextBox.SelectAll();
        }
        else
        {
            PasswordBox.Focus();
            PasswordBox.SelectAll();
        }
    }

    private void PasswordBox_PasswordChanged(
        object sender,
        RoutedEventArgs e)
    {
        if (_isUpdatingPassword)
            return;

        _isUpdatingPassword = true;

        PasswordTextBox.Text =
            PasswordBox.Password;

        PasswordTextBox.CaretIndex =
            PasswordTextBox.Text.Length;

        _isUpdatingPassword = false;
    }

    private void PasswordTextBox_TextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        if (_isUpdatingPassword)
            return;

        _isUpdatingPassword = true;

        PasswordBox.Password =
            PasswordTextBox.Text;

        _isUpdatingPassword = false;
    }

    private void ShowPasswordToggleButton_Checked(
        object sender,
        RoutedEventArgs e)
    {
        _isUpdatingPassword = true;

        PasswordTextBox.Text =
            PasswordBox.Password;

        PasswordBox.Visibility =
            Visibility.Collapsed;

        PasswordTextBox.Visibility =
            Visibility.Visible;

        PasswordTextBox.Focus();

        PasswordTextBox.CaretIndex =
            PasswordTextBox.Text.Length;

        ShowPasswordToggleButton.Content =
            "🙈";

        _isUpdatingPassword = false;
    }

    private void ShowPasswordToggleButton_Unchecked(
        object sender,
        RoutedEventArgs e)
    {
        _isUpdatingPassword = true;

        PasswordBox.Password =
            PasswordTextBox.Text;

        PasswordTextBox.Visibility =
            Visibility.Collapsed;

        PasswordBox.Visibility =
            Visibility.Visible;

        PasswordBox.Focus();

        ShowPasswordToggleButton.Content =
            "👁";

        _isUpdatingPassword = false;
    }

    private void ExitButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isSigningIn)
            return;

        System.Windows.Application
            .Current.Shutdown();
    }
}