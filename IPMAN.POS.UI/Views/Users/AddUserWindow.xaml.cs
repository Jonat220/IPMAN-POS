using IPMAN.Application.Models;
using IPMAN.Application.Services;
using System.Windows;
using System.Windows.Input;

namespace IPMAN.POS.UI.Views.Users;

public partial class AddUserWindow : Window
{
    private readonly IUserService _userService;
    private readonly UserSession _userSession;

    private readonly bool _isEditMode;
    private readonly int _userId;

    private bool _isSaving;

    public AddUserWindow(
        IUserService userService,
        UserSession userSession)
    {
        InitializeComponent();

        _userService = userService;
        _userSession = userSession;

        Loaded += AddUserWindow_Loaded;
    }

    public AddUserWindow(
        IUserService userService,
        UserSession userSession,
        int userId)
    {
        InitializeComponent();

        _userService = userService;
        _userSession = userSession;

        _isEditMode = true;
        _userId = userId;

        Loaded += AddUserWindow_Loaded;
    }

    private async void AddUserWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= AddUserWindow_Loaded;

        try
        {
            Mouse.OverrideCursor =
                Cursors.Wait;

            RoleComboBox.ItemsSource =
                await _userService.GetRolesAsync();

            RoleComboBox.SelectedValuePath =
                "Id";

            RoleComboBox.DisplayMemberPath =
                "Name";

            if (_isEditMode)
            {
                await LoadUserAsync();
            }
            else
            {
                RoleComboBox.SelectedIndex =
                    -1;

                FullNameTextBox.Focus();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"User information could not be loaded.\n\n{ex.Message}",
                "User Window Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Close();
        }
        finally
        {
            Mouse.OverrideCursor =
                null;
        }
    }

    private async Task LoadUserAsync()
    {
        var user =
            await _userService.GetByIdAsync(
                _userId);

        if (user == null)
        {
            throw new InvalidOperationException(
                "The selected user could not be found.");
        }

        Title =
            "ShopMaster POS - Edit User";

        WindowHeadingTextBlock.Text =
            "✏ Edit User";

        FullNameTextBox.Text =
            user.FullName;

        UsernameTextBox.Text =
            user.Username;

        ActiveCheckBox.IsChecked =
            user.IsActive;

        RoleComboBox.SelectedValue =
            user.RoleId;

        FullNameTextBox.Focus();
        FullNameTextBox.SelectAll();
    }

    private async void SaveButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isSaving)
            return;

        if (!TryBuildRequest(
                out UserRequest request))
        {
            return;
        }

        if (_isEditMode &&
     _userSession.CurrentUser == null)
        {
            MessageBox.Show(
                "Your login session is no longer available.",
                "Session Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        try
        {
            SetSavingState(true);

            if (_isEditMode)
            {
                await _userService.UpdateAsync(
                    request,
                    _userId,
                    _userSession.CurrentUser!.Id);

                MessageBox.Show(
                    "User updated successfully.",
                    "User Updated",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            else
            {
                await _userService.AddAsync(
                    request);

                MessageBox.Show(
                    "User added successfully.",
                    "User Added",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }

            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Save User Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            SetSavingState(false);
        }
    }

    private bool TryBuildRequest(
        out UserRequest request)
    {
        request =
            new UserRequest();

        string fullName =
            FullNameTextBox.Text.Trim();

        string username =
            UsernameTextBox.Text.Trim();

        string password =
            PasswordBox.Password;

        string confirmPassword =
            ConfirmPasswordBox.Password;

        if (string.IsNullOrWhiteSpace(fullName))
        {
            ShowValidation(
                "Enter the full name.",
                FullNameTextBox);

            return false;
        }

        if (fullName.Length < 2)
        {
            ShowValidation(
                "Full name must contain at least 2 characters.",
                FullNameTextBox);

            return false;
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            ShowValidation(
                "Enter the username.",
                UsernameTextBox);

            return false;
        }

        if (username.Length < 3)
        {
            ShowValidation(
                "Username must contain at least 3 characters.",
                UsernameTextBox);

            return false;
        }

        if (username.Any(char.IsWhiteSpace))
        {
            ShowValidation(
                "Username cannot contain spaces.",
                UsernameTextBox);

            return false;
        }

        bool passwordEntered =
            !string.IsNullOrWhiteSpace(password) ||
            !string.IsNullOrWhiteSpace(confirmPassword);

        if (!_isEditMode ||
            passwordEntered)
        {
            if (password.Length < 6)
            {
                MessageBox.Show(
                    "Password must contain at least 6 characters.",
                    "Invalid Password",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                PasswordBox.Focus();
                return false;
            }

            if (password != confirmPassword)
            {
                MessageBox.Show(
                    "Passwords do not match.",
                    "Password Mismatch",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                ConfirmPasswordBox.Focus();
                return false;
            }
        }

        if (RoleComboBox.SelectedValue
            is not int roleId ||
            roleId <= 0)
        {
            MessageBox.Show(
                "Select a valid role.",
                "Role Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            RoleComboBox.Focus();
            return false;
        }

        request = new UserRequest
        {
            Id = _userId,
            FullName = fullName,
            Username = username,
            Password = password,
            RoleId = roleId,
            IsActive =
                ActiveCheckBox.IsChecked == true
        };

        return true;
    }

    private static void ShowValidation(
        string message,
        System.Windows.Controls.TextBox textBox)
    {
        MessageBox.Show(
            message,
            "Invalid User",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);

        textBox.Focus();
        textBox.SelectAll();
    }

    private void SetSavingState(
        bool isSaving)
    {
        _isSaving =
            isSaving;

        SaveUserButton.IsEnabled =
            !isSaving;

        CancelUserButton.IsEnabled =
            !isSaving;

        FullNameTextBox.IsEnabled =
            !isSaving;

        UsernameTextBox.IsEnabled =
            !isSaving;

        PasswordBox.IsEnabled =
            !isSaving;

        ConfirmPasswordBox.IsEnabled =
            !isSaving;

        RoleComboBox.IsEnabled =
            !isSaving;

        ActiveCheckBox.IsEnabled =
            !isSaving;

        Mouse.OverrideCursor =
            isSaving
                ? Cursors.Wait
                : null;
    }

    private void CancelButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isSaving)
            return;

        DialogResult = false;
    }
}