using IPMAN.Application.Models;
using IPMAN.Application.Services;
using IPMAN.POS.UI.Models;
using IPMAN.POS.UI.Views.Receipts;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace IPMAN.POS.UI.Views.POS;

public partial class POSWindow : Window
{
    private readonly IProductService _productService;
    private readonly ISaleService _saleService;
    private readonly ObservableCollection<CartItem> _cart = new();
    private readonly UserSession _userSession;

    public POSWindow(IProductService productService, ISaleService saleService, UserSession userSession)
    {
        InitializeComponent();

        _productService = productService;
        _saleService = saleService;
        _userSession = userSession;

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
            if (existingItem.Quantity + 1 > product.QuantityInStock)
            {
                MessageBox.Show(
                    "Not enough stock available for this product.",
                    "Stock Limit",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                BarcodeTextBox.Clear();
                BarcodeTextBox.Focus();
                return;
            }

            existingItem.Quantity++;
            CartDataGrid.Items.Refresh();
        }
        else
        {
            if (product.QuantityInStock <= 0)
            {
                MessageBox.Show(
                    "This product is out of stock.",
                    "Out of Stock",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                BarcodeTextBox.Clear();
                BarcodeTextBox.Focus();
                return;
            }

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

        var request = new SaleRequest
        {
            CashReceived = cashReceived,
            Items = _cart.Select(item => new SaleRequestItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity
            }).ToList()
        };

        var completedSale = await _saleService.CompleteSaleAsync(request);

        if (completedSale == null)

        {
            MessageBox.Show("Sale could not be completed. Please check stock and try again.",
                "Sale Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        var receiptWindow = new ReceiptWindow(_saleService, _userSession, completedSale);

        receiptWindow.ShowDialog();

        StartNewSale();
    }

    private void CashReceivedTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateChange();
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

    private void StartNewSale()
    {
        _cart.Clear();
        CartDataGrid.Items.Refresh();

        CashReceivedTextBox.Clear();
        TotalTextBlock.Text = "GH₵0.00";
        ChangeTextBlock.Text = "GH₵0.00";

        BarcodeTextBox.Clear();
        BarcodeTextBox.Focus();
    }
    private void CancelSaleButton_Click(object sender, RoutedEventArgs e)
    {
        if (_cart.Count == 0)
        {
            StartNewSale();
            return;
        }

        var result = MessageBox.Show(
            "Are you sure you want to cancel this sale?",
            "Cancel Sale",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        StartNewSale();
    }
    private void RemoveItemButton_Click(object sender, RoutedEventArgs e)
    {
        if (CartDataGrid.SelectedItem is not CartItem selectedItem)
        {
            MessageBox.Show(
                "Please select an item to remove.",
                "No Selection",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        var result = MessageBox.Show(
            $"Remove '{selectedItem.ProductName}' from the cart?",
            "Remove Item",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        _cart.Remove(selectedItem);

        UpdateTotal();
        UpdateChange();

        BarcodeTextBox.Focus();
    }
    
}