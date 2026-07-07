using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Windows;
using System.Windows.Controls;

namespace IPMAN.POS.UI.Views.Suppliers;

public partial class SupplierWindow : Window
{
    private readonly ISupplierService _supplierService;
    private Supplier? _selectedSupplier;

    public SupplierWindow(ISupplierService supplierService)
    {
        InitializeComponent();

        _supplierService = supplierService;

        LoadSuppliers();
    }

    private async void LoadSuppliers()
    {
        SuppliersDataGrid.ItemsSource =
            await _supplierService.GetAllAsync();
    }

    private async void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SupplierNameTextBox.Text))
        {
            MessageBox.Show("Enter supplier name.");
            return;
        }

        if (await _supplierService.SupplierExistsAsync(
            SupplierNameTextBox.Text.Trim()))
        {
            MessageBox.Show("Supplier already exists.");
            return;
        }

        await _supplierService.AddAsync(new Supplier
        {
            Name = SupplierNameTextBox.Text.Trim(),
            ContactPerson = ContactPersonTextBox.Text.Trim(),
            PhoneNumber = PhoneNumberTextBox.Text.Trim(),
            Email = EmailTextBox.Text.Trim(),
            Address = AddressTextBox.Text.Trim()
        });

        MessageBox.Show("Supplier added successfully.");

        ClearControls();

        LoadSuppliers();
    }

    private async void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedSupplier == null)
        {
            MessageBox.Show("Select a supplier.");
            return;
        }

        _selectedSupplier.Name = SupplierNameTextBox.Text.Trim();
        _selectedSupplier.ContactPerson = ContactPersonTextBox.Text.Trim();
        _selectedSupplier.PhoneNumber = PhoneNumberTextBox.Text.Trim();
        _selectedSupplier.Email = EmailTextBox.Text.Trim();
        _selectedSupplier.Address = AddressTextBox.Text.Trim();

        await _supplierService.UpdateAsync(_selectedSupplier);

        MessageBox.Show("Supplier updated successfully.");

        ClearControls();

        LoadSuppliers();
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedSupplier == null)
        {
            MessageBox.Show("Select a supplier.");
            return;
        }

        if (MessageBox.Show(
            $"Delete {_selectedSupplier.Name}?",
            "Delete Supplier",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        await _supplierService.DeleteAsync(_selectedSupplier);

        MessageBox.Show("Supplier deleted.");

        ClearControls();

        LoadSuppliers();
    }

    private void SuppliersDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedSupplier =
            SuppliersDataGrid.SelectedItem as Supplier;

        if (_selectedSupplier == null)
            return;

        SupplierNameTextBox.Text = _selectedSupplier.Name;
        ContactPersonTextBox.Text = _selectedSupplier.ContactPerson;
        PhoneNumberTextBox.Text = _selectedSupplier.PhoneNumber;
        EmailTextBox.Text = _selectedSupplier.Email;
        AddressTextBox.Text = _selectedSupplier.Address;
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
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

        SuppliersDataGrid.SelectedItem = null;
        _selectedSupplier = null;

        SupplierNameTextBox.Focus();
    }
    private async void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        string searchText = SearchTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(searchText))
        {
            SuppliersDataGrid.ItemsSource =
                await _supplierService.GetAllAsync();
            return;
        }

        SuppliersDataGrid.ItemsSource =
            await _supplierService.SearchAsync(searchText);
    }
}