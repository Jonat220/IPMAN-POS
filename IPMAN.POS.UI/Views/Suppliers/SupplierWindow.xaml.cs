using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Net.Mail;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace IPMAN.POS.UI.Views.Suppliers;

public partial class SupplierWindow : Window
{
    private readonly ISupplierService _supplierService;

    private List<Supplier> _suppliers = new();
    private Supplier? _selectedSupplier;

    private bool _isLoading;
    private bool _isSaving;

    public SupplierWindow(
        ISupplierService supplierService)
    {
        InitializeComponent();

        _supplierService = supplierService;

        Loaded += SupplierWindow_Loaded;
    }

    private async void SupplierWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= SupplierWindow_Loaded;

        await LoadSuppliersAsync();

        SupplierNameTextBox.Focus();
    }

    private async Task LoadSuppliersAsync()
    {
        if (_isLoading)
            return;

        try
        {
            _isLoading = true;
            Mouse.OverrideCursor = Cursors.Wait;

            _suppliers =
                await _supplierService.GetAllAsync();

            ApplySearchFilter();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Suppliers could not be loaded.\n\n{ex.Message}",
                "Supplier Load Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            Mouse.OverrideCursor = null;
            _isLoading = false;
        }
    }

    private async void AddButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isSaving)
            return;

        if (!TryBuildSupplier(
                supplierId: 0,
                out Supplier supplier))
        {
            return;
        }

        try
        {
            SetOperationState(true);

            await _supplierService.AddAsync(
                supplier);

            MessageBox.Show(
                $"Supplier '{supplier.Name}' added successfully.",
                "Supplier Added",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ClearControls();

            await LoadSuppliersAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Supplier Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            SetOperationState(false);
        }
    }

    private async void UpdateButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isSaving)
            return;

        if (_selectedSupplier == null)
        {
            MessageBox.Show(
                "Please select a supplier to update.",
                "No Supplier Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        if (!TryBuildSupplier(
                _selectedSupplier.Id,
                out Supplier supplier))
        {
            return;
        }

        supplier.IsActive =
            _selectedSupplier.IsActive;

        supplier.CreatedAt =
            _selectedSupplier.CreatedAt;

        try
        {
            SetOperationState(true);

            await _supplierService.UpdateAsync(
                supplier);

            MessageBox.Show(
                $"Supplier '{supplier.Name}' updated successfully.",
                "Supplier Updated",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ClearControls();

            await LoadSuppliersAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Supplier Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            SetOperationState(false);
        }
    }

    private async void DeleteButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isSaving)
            return;

        if (_selectedSupplier == null)
        {
            MessageBox.Show(
                "Please select a supplier to deactivate.",
                "No Supplier Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        var confirmation = MessageBox.Show(
            $"Deactivate '{_selectedSupplier.Name}'?\n\n" +
            "The supplier will no longer appear in active supplier lists.",
            "Confirm Supplier Deactivation",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirmation != MessageBoxResult.Yes)
            return;

        string supplierName =
            _selectedSupplier.Name;

        try
        {
            SetOperationState(true);

            await _supplierService.DeleteAsync(
                _selectedSupplier);

            MessageBox.Show(
                $"Supplier '{supplierName}' has been deactivated.",
                "Supplier Deactivated",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ClearControls();

            await LoadSuppliersAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Supplier Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            SetOperationState(false);
        }
    }

    private bool TryBuildSupplier(
        int supplierId,
        out Supplier supplier)
    {
        supplier = new Supplier();

        string name =
            SupplierNameTextBox.Text.Trim();

        string contactPerson =
            ContactPersonTextBox.Text.Trim();

        string phoneNumber =
            PhoneNumberTextBox.Text.Trim();

        string email =
            EmailTextBox.Text.Trim();

        string address =
            AddressTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            ShowValidationMessage(
                "Enter the supplier name.",
                SupplierNameTextBox);

            return false;
        }

        if (name.Length < 2)
        {
            ShowValidationMessage(
                "Supplier name must contain at least 2 characters.",
                SupplierNameTextBox);

            return false;
        }

        if (name.Length > 150)
        {
            ShowValidationMessage(
                "Supplier name cannot exceed 150 characters.",
                SupplierNameTextBox);

            return false;
        }

        if (contactPerson.Length > 150)
        {
            ShowValidationMessage(
                "Contact person cannot exceed 150 characters.",
                ContactPersonTextBox);

            return false;
        }

        if (phoneNumber.Length > 30)
        {
            ShowValidationMessage(
                "Phone number cannot exceed 30 characters.",
                PhoneNumberTextBox);

            return false;
        }

        if (!string.IsNullOrWhiteSpace(phoneNumber) &&
            !IsValidPhoneNumber(phoneNumber))
        {
            ShowValidationMessage(
                "Enter a valid phone number.",
                PhoneNumberTextBox);

            return false;
        }

        if (email.Length > 200)
        {
            ShowValidationMessage(
                "Email cannot exceed 200 characters.",
                EmailTextBox);

            return false;
        }

        if (!string.IsNullOrWhiteSpace(email) &&
            !IsValidEmail(email))
        {
            ShowValidationMessage(
                "Enter a valid email address.",
                EmailTextBox);

            return false;
        }

        if (address.Length > 300)
        {
            ShowValidationMessage(
                "Address cannot exceed 300 characters.",
                AddressTextBox);

            return false;
        }

        supplier = new Supplier
        {
            Id = supplierId,
            Name = name,
            ContactPerson = contactPerson,
            PhoneNumber = phoneNumber,
            Email = email,
            Address = address,
            IsActive = true
        };

        return true;
    }

    private static bool IsValidEmail(
        string email)
    {
        try
        {
            var address =
                new MailAddress(email);

            return string.Equals(
                address.Address,
                email,
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static bool IsValidPhoneNumber(
        string phoneNumber)
    {
        int digitCount =
            phoneNumber.Count(char.IsDigit);

        if (digitCount < 7 ||
            digitCount > 15)
        {
            return false;
        }

        return phoneNumber.All(character =>
            char.IsDigit(character) ||
            character == '+' ||
            character == '-' ||
            character == ' ' ||
            character == '(' ||
            character == ')');
    }

    private static void ShowValidationMessage(
        string message,
        Control control)
    {
        MessageBox.Show(
            message,
            "Invalid Supplier",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);

        control.Focus();

        if (control is TextBox textBox)
        {
            textBox.SelectAll();
        }
    }

    private void SuppliersDataGrid_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        _selectedSupplier =
            SuppliersDataGrid.SelectedItem
                as Supplier;

        bool hasSelection =
            _selectedSupplier != null;

        UpdateSupplierButton.IsEnabled =
            hasSelection && !_isSaving;

        DeleteSupplierButton.IsEnabled =
            hasSelection && !_isSaving;

        if (_selectedSupplier == null)
            return;

        SupplierNameTextBox.Text =
            _selectedSupplier.Name;

        ContactPersonTextBox.Text =
            _selectedSupplier.ContactPerson;

        PhoneNumberTextBox.Text =
            _selectedSupplier.PhoneNumber;

        EmailTextBox.Text =
            _selectedSupplier.Email;

        AddressTextBox.Text =
            _selectedSupplier.Address;
    }

    private void ClearButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        ClearControls();
    }

    private void ClearControls()
    {
        SupplierNameTextBox.Clear();
        ContactPersonTextBox.Clear();
        PhoneNumberTextBox.Clear();
        EmailTextBox.Clear();
        AddressTextBox.Clear();

        SuppliersDataGrid.SelectedItem =
            null;

        _selectedSupplier =
            null;

        UpdateSupplierButton.IsEnabled =
            false;

        DeleteSupplierButton.IsEnabled =
            false;

        SupplierNameTextBox.Focus();
    }

    private void SearchTextBox_TextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        ApplySearchFilter();
    }

    private void ApplySearchFilter()
    {
        string searchText =
            SearchTextBox.Text.Trim();

        List<Supplier> filteredSuppliers;

        if (string.IsNullOrWhiteSpace(searchText))
        {
            filteredSuppliers =
                _suppliers;
        }
        else
        {
            filteredSuppliers =
                _suppliers
                    .Where(supplier =>
                        ContainsText(
                            supplier.Name,
                            searchText) ||

                        ContainsText(
                            supplier.ContactPerson,
                            searchText) ||

                        ContainsText(
                            supplier.PhoneNumber,
                            searchText) ||

                        ContainsText(
                            supplier.Email,
                            searchText) ||

                        ContainsText(
                            supplier.Address,
                            searchText))
                    .ToList();
        }

        SuppliersDataGrid.ItemsSource =
            filteredSuppliers;

        SupplierCountTextBlock.Text =
            filteredSuppliers.Count == 1
                ? "1 supplier"
                : $"{filteredSuppliers.Count:N0} suppliers";
    }

    private static bool ContainsText(
        string? value,
        string searchText)
    {
        return value?.Contains(
            searchText,
            StringComparison.OrdinalIgnoreCase) == true;
    }

    private void SetOperationState(
        bool isRunning)
    {
        _isSaving =
            isRunning;

        bool hasSelection =
            _selectedSupplier != null;

        AddSupplierButton.IsEnabled =
            !isRunning;

        UpdateSupplierButton.IsEnabled =
            !isRunning && hasSelection;

        DeleteSupplierButton.IsEnabled =
            !isRunning && hasSelection;

        ClearSupplierButton.IsEnabled =
            !isRunning;

        SupplierNameTextBox.IsEnabled =
            !isRunning;

        ContactPersonTextBox.IsEnabled =
            !isRunning;

        PhoneNumberTextBox.IsEnabled =
            !isRunning;

        EmailTextBox.IsEnabled =
            !isRunning;

        AddressTextBox.IsEnabled =
            !isRunning;

        SuppliersDataGrid.IsEnabled =
            !isRunning;

        Mouse.OverrideCursor =
            isRunning
                ? Cursors.Wait
                : null;
    }

    private void SupplierNameTextBox_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            ContactPersonTextBox.Focus();
        }
    }

    private void ContactPersonTextBox_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            PhoneNumberTextBox.Focus();
        }
    }

    private void PhoneNumberTextBox_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            EmailTextBox.Focus();
        }
    }

    private void EmailTextBox_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            AddressTextBox.Focus();
        }
    }
}