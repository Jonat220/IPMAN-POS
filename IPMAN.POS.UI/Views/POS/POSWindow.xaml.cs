using IPMAN.Application.Models;
using IPMAN.Application.Services;
using IPMAN.POS.UI.Models;
using IPMAN.POS.UI.Views.Receipts;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace IPMAN.POS.UI.Views.POS;

public partial class POSWindow : Window
{
    private readonly IProductService _productService;
    private readonly ISaleService _saleService;
    private readonly UserSession _userSession;

    private readonly ObservableCollection<CartItem> _cart = new();

    private bool _isCompletingSale;
    private bool _isProcessingBarcode;

    public POSWindow(
        IProductService productService,
        ISaleService saleService,
        UserSession userSession)
    {
        InitializeComponent();

        _productService = productService;
        _saleService = saleService;
        _userSession = userSession;

        CartDataGrid.ItemsSource = _cart;

        Loaded += POSWindow_Loaded;
    }

    private void POSWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= POSWindow_Loaded;
        BarcodeTextBox.Focus();
    }

    private async void BarcodeTextBox_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key != Key.Enter ||
            _isProcessingBarcode ||
            _isCompletingSale)
        {
            return;
        }

        e.Handled = true;

        string barcode =
            BarcodeTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(barcode))
        {
            BarcodeTextBox.Focus();
            return;
        }

        try
        {
            _isProcessingBarcode = true;
            BarcodeTextBox.IsEnabled = false;
            Mouse.OverrideCursor = Cursors.Wait;

            var product =
                await _productService
                    .GetByBarcodeAsync(barcode);

            if (product == null)
            {
                MessageBox.Show(
                    "No active product was found for this barcode.",
                    "Product Not Found",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            if (product.QuantityInStock <= 0)
            {
                MessageBox.Show(
                    $"'{product.Name}' is out of stock.",
                    "Out of Stock",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var existingItem =
                _cart.FirstOrDefault(item =>
                    item.ProductId == product.Id);

            if (existingItem == null)
            {
                _cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.SellingPrice,
                    Quantity = 1
                });
            }
            else
            {
                if (existingItem.Quantity >=
                    product.QuantityInStock)
                {
                    MessageBox.Show(
                        $"Only {product.QuantityInStock:N0} unit(s) of " +
                        $"'{product.Name}' are available.",
                        "Stock Limit",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                existingItem.Quantity++;

                RefreshCartGrid();
            }

            RefreshSaleSummary();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The barcode could not be processed.\n\n{ex.Message}",
                "Barcode Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            _isProcessingBarcode = false;
            BarcodeTextBox.IsEnabled = true;
            BarcodeTextBox.Clear();
            BarcodeTextBox.Focus();
            Mouse.OverrideCursor = null;
        }
    }

    private async void CompleteSaleButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isCompletingSale)
            return;

        if (_cart.Count == 0)
        {
            MessageBox.Show(
                "Add at least one product before completing the sale.",
                "Cart Empty",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            BarcodeTextBox.Focus();
            return;
        }

        if (_userSession.CurrentUser == null)
        {
            MessageBox.Show(
                "The current user session is no longer available. " +
                "Please log in again.",
                "Session Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            return;
        }

        if (PaymentMethodComboBox.SelectedItem
            is not ComboBoxItem selectedPaymentItem)
        {
            MessageBox.Show(
                "Select a payment method.",
                "Payment Method Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            PaymentMethodComboBox.Focus();
            return;
        }

        string paymentMethod =
            selectedPaymentItem.Content?.ToString()?.Trim()
            ?? string.Empty;

        if (!IsSupportedPaymentMethod(paymentMethod))
        {
            MessageBox.Show(
                "The selected payment method is not supported.",
                "Invalid Payment Method",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        decimal total =
            _cart.Sum(item => item.LineTotal);

        decimal amountReceived;

        if (IsCashPayment(paymentMethod))
        {
            if (!TryParseMoney(
                    CashReceivedTextBox.Text,
                    out amountReceived))
            {
                MessageBox.Show(
                    "Enter a valid amount received.",
                    "Payment Required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                CashReceivedTextBox.Focus();
                CashReceivedTextBox.SelectAll();
                return;
            }

            if (amountReceived < total)
            {
                MessageBox.Show(
                    $"The amount received is short by " +
                    $"GH₵{total - amountReceived:N2}.",
                    "Insufficient Payment",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                CashReceivedTextBox.Focus();
                CashReceivedTextBox.SelectAll();
                return;
            }
        }
        else
        {
            amountReceived = total;
        }

        var request = new SaleRequest
        {
            CashReceived = amountReceived,
            PaymentMethod = paymentMethod,

            Items = _cart
                .Select(item => new SaleRequestItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity
                })
                .ToList()
        };

        try
        {
            SetCheckoutState(true);

            var completedSale =
                await _saleService
                    .CompleteSaleAsync(request);

            if (completedSale == null)
            {
                MessageBox.Show(
                    "The sale could not be completed. Product stock may " +
                    "have changed. Please review the cart and try again.",
                    "Sale Failed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var receiptWindow = new ReceiptWindow(
                _saleService,
                _userSession,
                App.AppHost.Services
                    .GetRequiredService<ICompanyService>(),
                completedSale)
            {
                Owner = this
            };

            receiptWindow.ShowDialog();

            StartNewSale();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The sale could not be completed.\n\n{ex.Message}",
                "Sale Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            SetCheckoutState(false);
            BarcodeTextBox.Focus();
        }
    }

    private void SetCheckoutState(
        bool isCompletingSale)
    {
        _isCompletingSale = isCompletingSale;

        CompleteSaleButton.IsEnabled =
            !isCompletingSale;

        CancelSaleButton.IsEnabled =
            !isCompletingSale;

        RemoveSelectedButton.IsEnabled =
            !isCompletingSale;

        BarcodeTextBox.IsEnabled =
            !isCompletingSale;

        CartDataGrid.IsEnabled =
            !isCompletingSale;

        PaymentMethodComboBox.IsEnabled =
            !isCompletingSale;

        CashReceivedTextBox.IsEnabled =
            !isCompletingSale;

        Mouse.OverrideCursor =
            isCompletingSale
                ? Cursors.Wait
                : null;
    }

    private void CashReceivedTextBox_TextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        UpdateChange();
    }

    private void RefreshSaleSummary()
    {
        UpdateTotal();
        UpdateChange();

        if (!IsCurrentPaymentCash())
        {
            CashReceivedTextBox.Text =
                GetCartTotal().ToString(
                    "0.00",
                    CultureInfo.CurrentCulture);
        }
    }
    private void RefreshCartGrid()
    {
        CartDataGrid.CommitEdit(
            DataGridEditingUnit.Cell,
            true);

        CartDataGrid.CommitEdit(
            DataGridEditingUnit.Row,
            true);

        Dispatcher.BeginInvoke(
            new Action(() =>
            {
                CartDataGrid.Items.Refresh();
            }),
            DispatcherPriority.ContextIdle);
    }

    private decimal GetCartTotal()
    {
        return _cart.Sum(item => item.LineTotal);
    }

    private void UpdateTotal()
    {
        TotalTextBlock.Text =
            $"GH₵{GetCartTotal():N2}";
    }

    private void UpdateChange()
    {
        if (!IsCurrentPaymentCash())
        {
            ChangeTextBlock.Text = "GH₵0.00";
            return;
        }

        decimal total =
            GetCartTotal();

        if (!TryParseMoney(
                CashReceivedTextBox.Text,
                out decimal cashReceived))
        {
            ChangeTextBlock.Text = "GH₵0.00";
            return;
        }

        decimal change =
            Math.Max(0, cashReceived - total);

        ChangeTextBlock.Text =
            $"GH₵{change:N2}";
    }

    private void StartNewSale()
    {
        CartDataGrid.CommitEdit(
            DataGridEditingUnit.Cell,
            true);

        CartDataGrid.CommitEdit(
            DataGridEditingUnit.Row,
            true);

        _cart.Clear();

        CartDataGrid.SelectedItem = null;

        PaymentMethodComboBox.SelectedIndex = 0;

        CashReceivedTextBox.Clear();

        TotalTextBlock.Text = "GH₵0.00";
        ChangeTextBlock.Text = "GH₵0.00";

        BarcodeTextBox.Clear();
        BarcodeTextBox.Focus();
    }

    private void CancelSaleButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isCompletingSale)
            return;

        if (_cart.Count == 0)
        {
            StartNewSale();
            return;
        }

        var result = MessageBox.Show(
            "Cancel the current sale and clear every item from the cart?",
            "Cancel Sale",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        StartNewSale();
    }

    private void RemoveItemButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isCompletingSale)
            return;

        if (CartDataGrid.SelectedItem
            is not CartItem selectedItem)
        {
            MessageBox.Show(
                "Select an item to remove.",
                "No Item Selected",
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
        RefreshSaleSummary();
        BarcodeTextBox.Focus();
    }

    private async void IncreaseQuantityButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isCompletingSale ||
            (sender as Button)?.DataContext
                is not CartItem item)
        {
            return;
        }

        try
        {
            var product =
                await _productService
                    .GetByIdAsync(item.ProductId);

            if (product == null)
            {
                MessageBox.Show(
                    "This product is no longer active or could not be found.",
                    "Product Unavailable",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (item.Quantity >= product.QuantityInStock)
            {
                MessageBox.Show(
                    $"Only {product.QuantityInStock:N0} unit(s) of " +
                    $"'{product.Name}' are available.",
                    "Stock Limit",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            item.Quantity++;

            RefreshCartGrid();
            RefreshSaleSummary();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The quantity could not be increased.\n\n{ex.Message}",
                "Quantity Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            BarcodeTextBox.Focus();
        }
    }

    private void DecreaseQuantityButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isCompletingSale ||
            (sender as Button)?.DataContext
                is not CartItem item)
        {
            return;
        }

        if (item.Quantity <= 1)
        {
            MessageBox.Show(
                "Quantity cannot be less than 1. " +
                "Use Remove to delete the item.",
                "Minimum Quantity",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        item.Quantity--;

        RefreshCartGrid();
        RefreshSaleSummary();
        BarcodeTextBox.Focus();
    }

    private void RemoveCartItemButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isCompletingSale ||
            (sender as Button)?.DataContext
                is not CartItem item)
        {
            return;
        }

        _cart.Remove(item);
        RefreshSaleSummary();
        BarcodeTextBox.Focus();
    }

    private void CartDataGrid_CellEditEnding(
        object sender,
        DataGridCellEditEndingEventArgs e)
    {
        if (_isCompletingSale ||
            e.Row.Item is not CartItem item ||
            e.EditingElement is not TextBox editor)
        {
            return;
        }

        string enteredValue =
            editor.Text.Trim();

        Dispatcher.BeginInvoke(
    async () =>
    {
        await ValidateEditedQuantityAsync(
            item,
            enteredValue);
    },
    DispatcherPriority.ContextIdle);
    }

    private async Task ValidateEditedQuantityAsync(
    CartItem item,
    string enteredValue)
    {
        int originalQuantity =
            item.Quantity;

        if (!int.TryParse(
                enteredValue,
                out int requestedQuantity) ||
            requestedQuantity < 1 ||
            requestedQuantity > 1_000_000)
        {
            MessageBox.Show(
                "Enter a whole-number quantity between 1 and 1,000,000.",
                "Invalid Quantity",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            item.Quantity =
                originalQuantity;

            RefreshCartGrid();
            RefreshSaleSummary();

            return;
        }

        try
        {
            var product =
                await _productService
                    .GetByIdAsync(item.ProductId);

            if (product == null)
            {
                MessageBox.Show(
                    "This product is no longer active or could not be found.",
                    "Product Unavailable",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                item.Quantity =
                    originalQuantity;

                RefreshCartGrid();
                RefreshSaleSummary();

                return;
            }

            if (requestedQuantity >
                product.QuantityInStock)
            {
                MessageBox.Show(
                    $"Only {product.QuantityInStock:N0} unit(s) of " +
                    $"'{product.Name}' are available.",
                    "Stock Limit",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                item.Quantity =
                    originalQuantity;

                RefreshCartGrid();
                RefreshSaleSummary();

                return;
            }

            item.Quantity =
                requestedQuantity;

            RefreshCartGrid();
            RefreshSaleSummary();
        }
        catch (Exception ex)
        {
            item.Quantity =
                originalQuantity;

            RefreshCartGrid();
            RefreshSaleSummary();

            MessageBox.Show(
                $"The quantity could not be validated.\n\n{ex.Message}",
                "Quantity Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void PaymentMethodComboBox_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (PaymentMethodComboBox == null ||
            CashReceivedTextBox == null ||
            AmountReceivedLabel == null ||
            ChangeTextBlock == null)
        {
            return;
        }

        bool isCash =
            IsCurrentPaymentCash();

        CashReceivedTextBox.Visibility =
            isCash
                ? Visibility.Visible
                : Visibility.Collapsed;

        AmountReceivedLabel.Visibility =
            isCash
                ? Visibility.Visible
                : Visibility.Collapsed;

        if (isCash)
        {
            CashReceivedTextBox.Clear();
            UpdateChange();
        }
        else
        {
            CashReceivedTextBox.Text =
                GetCartTotal().ToString(
                    "0.00",
                    CultureInfo.CurrentCulture);

            ChangeTextBlock.Text =
                "GH₵0.00";
        }
    }

    private bool IsCurrentPaymentCash()
    {
        return PaymentMethodComboBox.SelectedItem
                   is ComboBoxItem item &&
               IsCashPayment(
                   item.Content?.ToString());
    }

    private static bool IsCashPayment(
        string? paymentMethod)
    {
        return string.Equals(
            paymentMethod?.Trim(),
            "Cash",
            StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSupportedPaymentMethod(
        string? paymentMethod)
    {
        return string.Equals(
                   paymentMethod,
                   "Cash",
                   StringComparison.OrdinalIgnoreCase) ||
               string.Equals(
                   paymentMethod,
                   "Mobile Money",
                   StringComparison.OrdinalIgnoreCase) ||
               string.Equals(
                   paymentMethod,
                   "Card",
                   StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseMoney(
        string? value,
        out decimal amount)
    {
        return decimal.TryParse(
                   value,
                   NumberStyles.Number,
                   CultureInfo.CurrentCulture,
                   out amount) ||
               decimal.TryParse(
                   value,
                   NumberStyles.Number,
                   CultureInfo.InvariantCulture,
                   out amount);
    }
}