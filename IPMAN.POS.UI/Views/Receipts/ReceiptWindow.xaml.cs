using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace IPMAN.POS.UI.Views.Receipts;

public partial class ReceiptWindow : Window
{
    private readonly ISaleService _saleService;
    private readonly UserSession _userSession;
    private readonly Sale _sale;

    public ReceiptWindow(ISaleService saleService, UserSession userSession, Sale sale)
    {
        InitializeComponent();

        _saleService = saleService;
        _userSession = userSession;
        _sale = sale;

        LoadReceipt();
    }

    private async void LoadReceipt()
    {
        var items = await _saleService.GetSaleItemsAsync(_sale.Id);

        InvoiceTextBlock.Text = _sale.SaleNumber;
        DateTextBlock.Text = _sale.SaleDate.ToString("dd MMM yyyy hh:mm tt");
        CashierTextBlock.Text = _userSession.CurrentUser?.FullName ?? "Unknown";

        ReceiptItemsControl.Items.Clear();

        foreach (var item in items)
        {
            var grid = new Grid { Margin = new Thickness(0, 2, 0, 2) };

            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(45) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });

            var product = new TextBlock { Text = item.Product?.Name, FontWeight = FontWeights.SemiBold };
            var qty = new TextBlock { Text = item.Quantity.ToString(), HorizontalAlignment = HorizontalAlignment.Center };
            var price = new TextBlock { Text = $"GH₵{item.UnitPrice:N2}", HorizontalAlignment = HorizontalAlignment.Right };
            var total = new TextBlock { Text = $"GH₵{item.LineTotal:N2}", HorizontalAlignment = HorizontalAlignment.Right };

            Grid.SetColumn(product, 0);
            Grid.SetColumn(qty, 1);
            Grid.SetColumn(price, 2);
            Grid.SetColumn(total, 3);

            grid.Children.Add(product);
            grid.Children.Add(qty);
            grid.Children.Add(price);
            grid.Children.Add(total);

            ReceiptItemsControl.Items.Add(grid);
        }

        TotalTextBlock.Text = $"TOTAL: GH₵{items.Sum(i => i.LineTotal):N2}";
        CashTextBlock.Text = $"Cash: GH₵{_sale.CashReceived:N2}";
        ChangeTextBlock.Text = $"Change: GH₵{_sale.ChangeGiven:N2}";
    }
}