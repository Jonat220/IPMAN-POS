using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Windows;

namespace IPMAN.POS.UI.Views.Users;

public partial class ResetPasswordWindow : Window
{
    private readonly IUserService _userService;
    private readonly User _user;

    public ResetPasswordWindow(
        IUserService userService,
        User user)
    {
        InitializeComponent();

        _userService = userService;
        _user = user;

        SelectedUserTextBlock.Text =
            $"User: {_user.FullName} ({_user.Username})";

        TemporaryPasswordBox.Focus();
    }

    private async void ResetPasswordButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        string temporaryPassword =
            TemporaryPasswordBox.Password;

        string confirmation =
            ConfirmPasswordBox.Password;

        if (string.IsNullOrWhiteSpace(temporaryPassword))
        {
            MessageBox.Show(
                "Enter a temporary password.",
                "Password Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            TemporaryPasswordBox.Focus();
            return;
        }

        if (temporaryPassword.Length < 6)
        {
            MessageBox.Show(
                "The temporary password must contain at least 6 characters.",
                "Password Too Short",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            TemporaryPasswordBox.Focus();
            return;
        }

        if (temporaryPassword != confirmation)
        {
            MessageBox.Show(
                "The passwords do not match.",
                "Password Mismatch",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            ConfirmPasswordBox.Focus();
            return;
        }

        var result = MessageBox.Show(
            $"Reset the password for '{_user.FullName}'?",
            "Confirm Password Reset",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        try
        {
            await _userService.ResetPasswordAsync(
                _user.Id,
                temporaryPassword);

            MessageBox.Show(
                "Password reset successfully.\n\n" +
                "Give the temporary password to the user securely.",
                "Password Reset",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Reset Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void CancelButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}