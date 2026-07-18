using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace IPMAN.POS.UI.Views.Sales;

public partial class SalesHistoryWindow : Window
{
    private readonly ISaleService _saleService;

    private List<Sale> _sales = new();

    private bool _isLoading;
    private bool _isOpeningDetails;

    public SalesHistoryWindow(
        ISaleService saleService)
    {
        InitializeComponent();

        _saleService = saleService;

        Loaded += SalesHistoryWindow_Loaded;
    }

    private async void SalesHistoryWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= SalesHistoryWindow_Loaded;

        await LoadSalesAsync();

        SearchTextBox.Focus();
    }

    private async Task LoadSalesAsync()
    {
        if (_isLoading)
            return;

        try
        {
            _isLoading = true;

            SalesDataGrid.IsEnabled = false;
            SearchTextBox.IsEnabled = false;

            LoadingStatusTextBlock.Text =
                "Loading sales...";

            Mouse.OverrideCursor =
                Cursors.Wait;

            _sales =
                await _saleService
                    .GetAllSalesAsync();

            ApplySearchFilter();

            LoadingStatusTextBlock.Text =
                _sales.Count == 0
                    ? "No completed sales"
                    : "Ready";
        }
        catch (Exception ex)
        {
            LoadingStatusTextBlock.Text =
                "Sales could not be loaded";

            MessageBox.Show(
                $"Sales history could not be loaded.\n\n{ex.Message}",
                "Sales History Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            SalesDataGrid.IsEnabled = true;
            SearchTextBox.IsEnabled = true;

            Mouse.OverrideCursor = null;
            _isLoading = false;
        }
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

        List<Sale> filteredSales;

        if (string.IsNullOrWhiteSpace(
                searchText))
        {
            filteredSales =
                _sales;
        }
        else
        {
            filteredSales =
                _sales
                    .Where(sale =>
                        ContainsText(
                            sale.SaleNumber,
                            searchText) ||

                        ContainsText(
                            sale.PaymentMethod,
                            searchText) ||

                        ContainsText(
                            sale.SaleDate.ToString(
                                "dd MMM yyyy hh:mm tt"),
                            searchText) ||

                        ContainsText(
                            sale.TotalAmount.ToString("N2"),
                            searchText) ||

                        ContainsText(
                            sale.CashReceived.ToString("N2"),
                            searchText) ||

                        ContainsText(
                            sale.ChangeGiven.ToString("N2"),
                            searchText))
                    .ToList();
        }

        SalesDataGrid.ItemsSource =
            filteredSales;

        SalesCountTextBlock.Text =
            filteredSales.Count == 1
                ? "1 sale"
                : $"{filteredSales.Count:N0} sales";
    }

    private static bool ContainsText(
        string? value,
        string searchText)
    {
        return value?.Contains(
            searchText,
            StringComparison.OrdinalIgnoreCase) == true;
    }

    private void SalesDataGrid_MouseDoubleClick(
    object sender,
    MouseButtonEventArgs e)
    {
        if (_isLoading ||
            _isOpeningDetails)
        {
            return;
        }

        if (SalesDataGrid.SelectedItem
            is not Sale selectedSale)
        {
            return;
        }

        try
        {
            _isOpeningDetails = true;

            SalesDataGrid.IsEnabled =
                false;

            var detailsWindow =
                new SaleDetailsWindow(
                    _saleService,
                    selectedSale)
                {
                    Owner = this
                };

            detailsWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Sale details could not be opened.\n\n{ex.Message}",
                "Sale Details Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            SalesDataGrid.IsEnabled =
                true;

            _isOpeningDetails =
                false;
        }
    }
}