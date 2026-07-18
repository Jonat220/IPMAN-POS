using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.POS.UI.Utilities;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace IPMAN.POS.UI.Views.Users;

public partial class UserManagementWindow : Window
{
    private readonly IUserService _userService;
    private readonly UserSession _userSession;

    private List<User> _users = new();

    private bool _isLoading;
    private bool _isProcessing;

    public UserManagementWindow(
        IUserService userService,
        UserSession userSession)
    {
        InitializeComponent();

        _userService = userService;
        _userSession = userSession;

        Loaded += UserManagementWindow_Loaded;
    }

    private async void UserManagementWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= UserManagementWindow_Loaded;

        await LoadUsersAsync();

        SearchTextBox.Focus();
    }

    private async Task LoadUsersAsync()
    {
        if (_isLoading)
            return;

        try
        {
            _isLoading = true;

            UsersDataGrid.IsEnabled =
                false;

            SearchTextBox.IsEnabled =
                false;

            Mouse.OverrideCursor =
                Cursors.Wait;

            _users =
                await _userService.GetAllAsync();

            ApplySearchFilter();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Users could not be loaded.\n\n{ex.Message}",
                "User Load Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            UsersDataGrid.IsEnabled =
                true;

            SearchTextBox.IsEnabled =
                true;

            Mouse.OverrideCursor =
                null;

            _isLoading =
                false;

            UpdateActionButtons();
        }
    }

    private async void AddUserButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isProcessing ||
            _isLoading)
        {
            return;
        }

        try
        {
            SetProcessingState(true);

            var window =
     ScopedWindow.Create<AddUserWindow>(
         App.AppHost.Services);

            window.Owner =
                this;

            bool? result =
                window.ShowDialog();

            if (result == true)
            {
                UsersDataGrid.SelectedItem =
                    null;

                await LoadUsersAsync();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The Add User window could not be opened.\n\n{ex.Message}",
                "User Management Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            SetProcessingState(false);
        }
    }

    private async void EditUserButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isProcessing ||
            _isLoading)
        {
            return;
        }

        if (UsersDataGrid.SelectedItem
            is not User selectedUser)
        {
            MessageBox.Show(
                "Please select a user to edit.",
                "No User Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        try
        {
            SetProcessingState(true);

            var window =
                new AddUserWindow(
                    _userService,
                    _userSession,
                    selectedUser.Id)
                {
                    Owner = this
                };

            bool? result =
                window.ShowDialog();

            if (result == true)
            {
                UsersDataGrid.SelectedItem =
                    null;

                await LoadUsersAsync();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The selected user could not be edited.\n\n{ex.Message}",
                "User Management Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            SetProcessingState(false);
        }
    }

    private async void ToggleStatusButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isProcessing ||
            _isLoading)
        {
            return;
        }

        if (UsersDataGrid.SelectedItem
            is not User selectedUser)
        {
            MessageBox.Show(
                "Please select a user.",
                "No User Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        User? currentUser =
    _userSession.CurrentUser;

        if (currentUser == null)
        {
            MessageBox.Show(
                "Your login session is no longer available.",
                "Session Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        string action =
            selectedUser.IsActive
                ? "deactivate"
                : "activate";

        var result =
            MessageBox.Show(
                $"Are you sure you want to {action} " +
                $"'{selectedUser.FullName}'?",
                "Confirm Status Change",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        try
        {
            SetProcessingState(true);

            await _userService.ToggleStatusAsync(
    selectedUser.Id,
    currentUser.Id);

            MessageBox.Show(
                selectedUser.IsActive
                    ? $"User '{selectedUser.FullName}' was deactivated successfully."
                    : $"User '{selectedUser.FullName}' was activated successfully.",
                "User Status Updated",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            UsersDataGrid.SelectedItem =
                null;

            await LoadUsersAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Status Change Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            SetProcessingState(false);
        }
    }

    private async void ResetPasswordButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isProcessing ||
            _isLoading)
        {
            return;
        }

        if (UsersDataGrid.SelectedItem
            is not User selectedUser)
        {
            MessageBox.Show(
                "Please select a user first.",
                "No User Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        var result =
            MessageBox.Show(
                $"Reset the password for '{selectedUser.FullName}'?",
                "Confirm Password Reset",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        try
        {
            SetProcessingState(true);

            var window =
                new ResetPasswordWindow(
                    _userService,
                    selectedUser)
                {
                    Owner = this
                };

            bool? dialogResult =
                window.ShowDialog();

            if (dialogResult == true)
            {
                MessageBox.Show(
                    $"The password for '{selectedUser.FullName}' " +
                    "was reset successfully.",
                    "Password Reset",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                UsersDataGrid.SelectedItem =
                    null;

                await LoadUsersAsync();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The password could not be reset.\n\n{ex.Message}",
                "Password Reset Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            SetProcessingState(false);
        }
    }

    private void UsersDataGrid_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        UpdateActionButtons();
    }

    private void SearchTextBox_SearchTextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        ApplySearchFilter();
    }

    private void ApplySearchFilter()
    {
        string searchText =
            SearchTextBox.Text.Trim();

        List<User> filteredUsers;

        if (string.IsNullOrWhiteSpace(
                searchText))
        {
            filteredUsers =
                _users;
        }
        else
        {
            filteredUsers =
                _users
                    .Where(user =>
                        user.FullName.Contains(
                            searchText,
                            StringComparison.OrdinalIgnoreCase) ||

                        user.Username.Contains(
                            searchText,
                            StringComparison.OrdinalIgnoreCase) ||

                        (user.Role?.Name?.Contains(
                            searchText,
                            StringComparison.OrdinalIgnoreCase) ?? false) ||

                        (user.IsActive
                            ? "Active"
                            : "Inactive")
                        .Contains(
                            searchText,
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();
        }

        UsersDataGrid.ItemsSource =
            filteredUsers;
    }

    private void SetProcessingState(
        bool isProcessing)
    {
        _isProcessing =
            isProcessing;

        AddUserButton.IsEnabled =
            !isProcessing;

        SearchTextBox.IsEnabled =
            !isProcessing;

        UsersDataGrid.IsEnabled =
            !isProcessing;

        Mouse.OverrideCursor =
            isProcessing
                ? Cursors.Wait
                : null;

        UpdateActionButtons();
    }

    private void UpdateActionButtons()
    {
        bool hasSelection =
            UsersDataGrid.SelectedItem
                is User;

        bool canUseSelection =
            hasSelection &&
            !_isProcessing &&
            !_isLoading;

        EditUserButton.IsEnabled =
            canUseSelection;

        ResetPasswordButton.IsEnabled =
            canUseSelection;

        ChangeStatusButton.IsEnabled =
            canUseSelection;
    }
}