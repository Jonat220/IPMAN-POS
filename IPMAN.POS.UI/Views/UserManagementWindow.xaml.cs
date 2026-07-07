using IPMAN.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace IPMAN.POS.UI.Views.Users;

public partial class UserManagementWindow : Window
{
    private readonly IUserService _userService;

    public UserManagementWindow(IUserService userService)
    {
        InitializeComponent();

        _userService = userService;

        LoadUsers();
    }

    private async void LoadUsers()
    {
        UsersDataGrid.ItemsSource = null;
        UsersDataGrid.ItemsSource = await _userService.GetAllAsync();
    }

    private void AddUserButton_Click(object sender, RoutedEventArgs e)
    {
        var window = App.AppHost.Services
            .GetRequiredService<AddUserWindow>();

        window.ShowDialog();

        UsersDataGrid.SelectedItem = null;
        LoadUsers();
    }

    private void EditUserButton_Click(object sender, RoutedEventArgs e)
    {
        if (UsersDataGrid.SelectedItem is not IPMAN.Domain.Entities.User selectedUser)
        {
            MessageBox.Show("Please select a user to edit.");
            return;
        }

        var window = new AddUserWindow(_userService, selectedUser.Id);

        window.ShowDialog();

        UsersDataGrid.SelectedItem = null;
        LoadUsers();
    }
    private async void ToggleStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (UsersDataGrid.SelectedItem is not IPMAN.Domain.Entities.User selectedUser)
        {
            MessageBox.Show("Please select a user.");
            return;
        }

        string action = selectedUser.IsActive ? "deactivate" : "activate";

        var result = MessageBox.Show(
            $"Are you sure you want to {action} '{selectedUser.FullName}'?",
            "Confirm",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        try
        {
            await _userService.ToggleStatusAsync(selectedUser.Id);

            LoadUsers();

            MessageBox.Show(
                $"User successfully {action}d.",
                "Success",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message,
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}