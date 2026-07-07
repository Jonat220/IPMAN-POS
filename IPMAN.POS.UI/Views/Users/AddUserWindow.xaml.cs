using IPMAN.Application.Models;
using IPMAN.Application.Services;
using System.Windows;

namespace IPMAN.POS.UI.Views.Users;

public partial class AddUserWindow : Window
{
    private readonly IUserService _userService;
    private readonly bool _isEditMode;
    private readonly int _userId;

    public AddUserWindow(IUserService userService)
    {
        InitializeComponent();
        _userService = userService;

        Loaded += AddUserWindow_Loaded;
    }

    public AddUserWindow(IUserService userService, int userId)
    {
        InitializeComponent();
        _userService = userService;
        _isEditMode = true;
        _userId = userId;

        Loaded += AddUserWindow_Loaded;
    }

    private async void AddUserWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            RoleComboBox.ItemsSource = await _userService.GetRolesAsync();
            RoleComboBox.SelectedValuePath = "Id";
            RoleComboBox.DisplayMemberPath = "Name";

            if (_isEditMode)
                await LoadUserAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "User Window Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadUserAsync()
    {
        var user = await _userService.GetByIdAsync(_userId);

        if (user == null)
        {
            MessageBox.Show("User not found.");
            Close();
            return;
        }

        Title = "Edit User";

        FullNameTextBox.Text = user.FullName;
        UsernameTextBox.Text = user.Username;
        ActiveCheckBox.IsChecked = user.IsActive;
        RoleComboBox.SelectedValue = user.RoleId;
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(FullNameTextBox.Text))
        {
            MessageBox.Show("Enter full name.");
            return;
        }

        if (string.IsNullOrWhiteSpace(UsernameTextBox.Text))
        {
            MessageBox.Show("Enter username.");
            return;
        }

        if (!_isEditMode && string.IsNullOrWhiteSpace(PasswordBox.Password))
        {
            MessageBox.Show("Enter password.");
            return;
        }

        if (PasswordBox.Password != ConfirmPasswordBox.Password)
        {
            MessageBox.Show("Passwords do not match.");
            return;
        }

        if (RoleComboBox.SelectedValue == null)
        {
            MessageBox.Show("Select a role.");
            return;
        }

        try
        {
            var request = new UserRequest
            {
                Id = _userId,
                FullName = FullNameTextBox.Text.Trim(),
                Username = UsernameTextBox.Text.Trim(),
                Password = PasswordBox.Password,
                RoleId = (int)RoleComboBox.SelectedValue,
                IsActive = ActiveCheckBox.IsChecked == true
            };

            if (_isEditMode)
            {
                await _userService.UpdateAsync(request, _userId);
                MessageBox.Show("User updated successfully.");
            }
            else
            {
                await _userService.AddAsync(request);
                MessageBox.Show("User added successfully.");
            }

            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Save User Failed",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}