using IPMAN.Application.Services;
using IPMAN.POS.UI.Models;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using IPMAN.Domain.Entities;

namespace IPMAN.POS.UI.Views.POS;

public partial class POSWindow : Window
{
    private readonly IProductService _productService;
    private readonly ObservableCollection<CartItem> _cart = new();
    private readonly ISaleService _saleService;

    public POSWindow(
    IProductService productService,
    ISaleService saleService)
    {
        InitializeComponent();

        _productService = productService;
        _saleService = saleService;

        _productService = productService;
        CartDataGrid.ItemsSource = _cart;

        BarcodeTextBox.Focus();
    }

    private async void BarcodeTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        string barcode = BarcodeTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(barcode))
            return;

        var product = await _productService.GetByBarcodeAsync(barcode);

        if (product == null)
        {
            MessageBox.Show("Product not found.");
            BarcodeTextBox.Clear();
            BarcodeTextBox.Focus();
            return;
        }

        var existingItem = _cart.FirstOrDefault(c => c.ProductId == product.Id);

        if (existingItem != null)
        {
            existingItem.Quantity++;
            CartDataGrid.Items.Refresh();
        }
        else
        {
            _cart.Add(new CartItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.SellingPrice,
                Quantity = 1
            });
        }

        UpdateTotal();
        UpdateChange();

        BarcodeTextBox.Clear();
        BarcodeTextBox.Focus();
    }

    private void UpdateTotal()
    {
        decimal total = _cart.Sum(item => item.LineTotal);
        TotalTextBlock.Text = $"GH₵{total:N2}";
    }

    private void UpdateChange()
    {
        decimal total = _cart.Sum(item => item.LineTotal);

        if (!decimal.TryParse(CashReceivedTextBox.Text, out decimal cashReceived))
        {
            ChangeTextBlock.Text = "GH₵0.00";
            return;
        }

        decimal change = cashReceived - total;
        ChangeTextBlock.Text = $"GH₵{change:N2}";
    }

    private void CashReceivedTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateChange();
    }

    private async void CompleteSaleButton_Click(object sender, RoutedEventArgs e)
    {
        if (_cart.Count == 0)
        {
            MessageBox.Show("The cart is empty.", "No Items",
                MessageBoxButton.OK, MessageBoxImage.Warning);

            BarcodeTextBox.Focus();
            return;
        }

        decimal total = _cart.Sum(item => item.LineTotal);

        if (!decimal.TryParse(CashReceivedTextBox.Text, out decimal cashReceived))
        {
            MessageBox.Show("Enter the cash received.", "Payment Required",
                MessageBoxButton.OK, MessageBoxImage.Warning);

            CashReceivedTextBox.Focus();
            return;
        }

        if (cashReceived < total)
        {
            MessageBox.Show("The cash received is less than the total amount.",
                "Insufficient Payment",
                MessageBoxButton.OK, MessageBoxImage.Warning);

            CashReceivedTextBox.Focus();
            return;
        }

        var sale = new Sale
        {
            SaleNumber = $"INV-{DateTime.Now:yyyyMMddHHmmss}",
            SaleDate = DateTime.Now,
            TotalAmount = total,
            CashReceived = cashReceived,
            ChangeGiven = cashReceived - total
        };

        var saleItems = _cart.Select(item => new SaleItem
        {
            ProductId = item.ProductId,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            LineTotal = item.LineTotal
        }).ToList();

        await _saleService.CompleteSaleAsync(sale, saleItems);

        MessageBox.Show(
            "Sale completed successfully! 🎉",
            "Success",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }