using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Linq;
using System.Windows;

namespace IPMAN.POS.UI.Views.Sales;

public partial class SaleDetailsWindow : Window
{
    private readonly ISaleService _saleService;
    private readonly Sale _sale;

    public SaleDetailsWindow(
        ISaleService saleService,
        Sale sale)
    {
        InitializeComponent();

        _saleService = saleService;
        _sale = sale;

        InvoiceTextBlock.Text = $"Invoice: {_sale.SaleNumber}";

        LoadSaleItems();
    }

    private async void LoadSaleItems()
    {
        var items = await _saleService.GetSaleItemsAsync(_sale.Id);

        SaleItemsDataGrid.ItemsSource = items;

        TotalTextBlock.Text =
            $"GH₵{items.Sum(i => i.LineTotal):N2}";
    }
}