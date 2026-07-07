using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Windows;
using System.Windows.Input;

namespace IPMAN.POS.UI.Views.Sales;

public partial class SalesHistoryWindow : Window
{
    private readonly ISaleService _saleService;

    public SalesHistoryWindow(ISaleService saleService)
    {
        InitializeComponent();

        _saleService = saleService;

        LoadSales();
    }

    private async void LoadSales()
    {
        SalesDataGrid.ItemsSource = await _saleService.GetAllSalesAsync();
    }

    private void SalesDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SalesDataGrid.SelectedItem is not Sale selectedSale)
            return;

        var detailsWindow = new SaleDetailsWindow(_saleService, selectedSale);
        detailsWindow.ShowDialog();
    }
}