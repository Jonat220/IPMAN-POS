using IPMAN.Application.Common;
using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace IPMAN.POS.UI.Views.Inventory;

public partial class InventoryWindow : Window
{
    private readonly IInventoryService _inventoryService;
    private readonly UserSession _userSession;

    private List<Product> _products = new();
    private List<StockMovement> _stockHistory = new();

    private bool _isLoading;
    private bool _isSaving;

    public InventoryWindow(
        IInventoryService inventoryService,
        UserSession userSession)
    {
        InitializeComponent();

        _inventoryService = inventoryService;
        _userSession = userSession;

        Loaded += InventoryWindow_Loaded;
    }

    private async void InventoryWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= InventoryWindow_Loaded;

        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        if (_isLoading)
            return;

        try
        {
            _isLoading = true;
            Mouse.OverrideCursor = Cursors.Wait;

            _products =
                await _inventoryService.GetProductsAsync();

            ProductComboBox.ItemsSource = _products;
            ProductComboBox.DisplayMemberPath = "Name";
            ProductComboBox.SelectedValuePath = "Id";

            MovementTypeComboBox.ItemsSource =
                new List<string>
                {
                    StockMovementTypes.StockIn,
                    StockMovementTypes.StockOut,
                    StockMovementTypes.CustomerReturn,
                    StockMovementTypes.StockTake
                };

            if (MovementTypeComboBox.SelectedIndex < 0)
            {
                MovementTypeComboBox.SelectedIndex = 0;
            }

            _stockHistory =
                await _inventoryService
                    .GetAllStockHistoryAsync();

            ApplySearchFilter();
            UpdateSelectedProductStock();
            UpdateMovementInstructions();

            OperationStatusTextBlock.Text = "Ready";
        }
        catch (Exception ex)
        {
            OperationStatusTextBlock.Text =
                "Inventory information could not be loaded.";

            MessageBox.Show(
                $"Inventory information could not be loaded.\n\n{ex.Message}",
                "Inventory Load Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            Mouse.OverrideCursor = null;
            _isLoading = false;
        }
    }

    private async void SaveMovementButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isSaving)
            return;
        if (_userSession.CurrentUser == null)
        {
            MessageBox.Show(
                "Your login session is no longer available.\n\n" +
                "Please sign in again before recording stock movements.",
                "Session Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        if (ProductComboBox.SelectedValue is not int productId ||
            productId <= 0)
        {
            MessageBox.Show(
                "Please select a product.",
                "Product Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            ProductComboBox.Focus();
            return;
        }

        string movementType =
            MovementTypeComboBox.SelectedItem?.ToString()?.Trim()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(movementType))
        {
            MessageBox.Show(
                "Please select a movement type.",
                "Movement Type Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            MovementTypeComboBox.Focus();
            return;
        }

        if (!int.TryParse(
                QuantityTextBox.Text.Trim(),
                out int quantity))
        {
            MessageBox.Show(
                movementType == StockMovementTypes.StockTake
                    ? "Enter a valid physical stock count."
                    : "Enter a valid quantity.",
                "Invalid Quantity",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            QuantityTextBox.Focus();
            QuantityTextBox.SelectAll();
            return;
        }

        if (movementType == StockMovementTypes.StockTake)
        {
            if (quantity < 0)
            {
                MessageBox.Show(
                    "Physical stock count cannot be negative.",
                    "Invalid Physical Count",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                QuantityTextBox.Focus();
                QuantityTextBox.SelectAll();
                return;
            }
        }
        else if (quantity <= 0)
        {
            MessageBox.Show(
                "Quantity must be greater than zero.",
                "Invalid Quantity",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            QuantityTextBox.Focus();
            QuantityTextBox.SelectAll();
            return;
        }

        if (quantity > 10_000_000)
        {
            MessageBox.Show(
                "Quantity is unreasonably high.",
                "Invalid Quantity",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            QuantityTextBox.Focus();
            QuantityTextBox.SelectAll();
            return;
        }

        string reason =
            ReasonTextBox.Text.Trim();

        if ((movementType == StockMovementTypes.StockOut ||
             movementType == StockMovementTypes.StockTake) &&
            string.IsNullOrWhiteSpace(reason))
        {
            MessageBox.Show(
                movementType == StockMovementTypes.StockTake
                    ? "Enter a reason for the stock take."
                    : "Enter a reason for removing stock.",
                "Reason Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            ReasonTextBox.Focus();
            return;
        }

        if (reason.Length > 300)
        {
            MessageBox.Show(
                "Reason cannot exceed 300 characters.",
                "Reason Too Long",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            ReasonTextBox.Focus();
            ReasonTextBox.SelectAll();
            return;
        }

        var selectedProduct =
            ProductComboBox.SelectedItem as Product;

        if (selectedProduct == null)
        {
            MessageBox.Show(
                "The selected product could not be loaded.",
                "Invalid Product",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            ProductComboBox.Focus();
            return;
        }

        if (movementType == StockMovementTypes.StockOut &&
            quantity > selectedProduct.QuantityInStock)
        {
            MessageBox.Show(
                $"Insufficient stock for '{selectedProduct.Name}'.\n\n" +
                $"Available: {selectedProduct.QuantityInStock:N0}\n" +
                $"Requested: {quantity:N0}",
                "Insufficient Stock",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            QuantityTextBox.Focus();
            QuantityTextBox.SelectAll();
            return;
        }
        if (movementType == StockMovementTypes.StockTake &&
    quantity == selectedProduct.QuantityInStock)
        {
            MessageBox.Show(
                "The physical stock count matches the current system stock.\n\n" +
                "No adjustment is required.",
                "No Stock Difference",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            QuantityTextBox.Focus();
            QuantityTextBox.SelectAll();
            return;
        }
      
        string confirmationMessage =
            BuildConfirmationMessage(
                selectedProduct,
                movementType,
                quantity,
                reason);

        var confirmation = MessageBox.Show(
            confirmationMessage,
            "Confirm Stock Movement",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirmation != MessageBoxResult.Yes)
            return;

        try
        {
            SetSavingState(true);

            int userId =
    _userSession.CurrentUser.Id;

            await _inventoryService.SaveMovementAsync(
                productId,
                movementType,
                quantity,
                reason,
                userId);

            MessageBox.Show(
                "Stock movement saved successfully.",
                "Inventory Updated",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ClearControls();
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            OperationStatusTextBlock.Text =
                "Stock movement failed.";

            MessageBox.Show(
                ex.Message,
                "Inventory Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            SetSavingState(false);
        }
    }

    private static string BuildConfirmationMessage(
        Product? product,
        string movementType,
        int quantity,
        string reason)
    {
        string productName =
            product?.Name ?? "Selected product";

        int currentStock =
            product?.QuantityInStock ?? 0;

        string resultDescription =
            movementType switch
            {
                StockMovementTypes.StockIn =>
                    $"New stock: {currentStock + quantity:N0}",

                StockMovementTypes.CustomerReturn =>
                    $"New stock: {currentStock + quantity:N0}",

                StockMovementTypes.StockOut =>
                    $"New stock: {currentStock - quantity:N0}",

                StockMovementTypes.StockTake =>
                    $"Physical count will become the new stock: {quantity:N0}",

                _ => string.Empty

            };


        string reasonText =
            string.IsNullOrWhiteSpace(reason)
                ? "No reason entered"
                : reason;

        return
            $"Product: {productName}\n" +
            $"Movement: {movementType}\n" +
            $"Current stock: {currentStock:N0}\n" +
            $"Quantity: {quantity:N0}\n" +
            $"{resultDescription}\n" +
            $"Reason: {reasonText}\n\n" +
            "Save this stock movement?";


    }

    private void SetSavingState(
        bool isSaving)
    {
        _isSaving = isSaving;

        SaveMovementButton.IsEnabled =
            !isSaving;

        ProductComboBox.IsEnabled =
            !isSaving;

        MovementTypeComboBox.IsEnabled =
            !isSaving;

        QuantityTextBox.IsEnabled =
            !isSaving;

        ReasonTextBox.IsEnabled =
            !isSaving;

        Mouse.OverrideCursor =
            isSaving
                ? Cursors.Wait
                : null;

        OperationStatusTextBlock.Text =
            isSaving
                ? "Saving stock movement..."
                : "Ready";
    }

    private void ProductComboBox_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        UpdateSelectedProductStock();
    }

    private void UpdateSelectedProductStock()
    {
        if (ProductComboBox.SelectedItem
            is not Product product)
        {
            SelectedProductStockTextBlock.Text =
                "Current stock: —";

            return;
        }

        SelectedProductStockTextBlock.Text =
            $"Current stock: {product.QuantityInStock:N0}";
    }

    private void MovementTypeComboBox_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        UpdateMovementInstructions();
    }

    private void UpdateMovementInstructions()
    {
        string movementType =
            MovementTypeComboBox.SelectedItem?.ToString()
            ?? string.Empty;

        switch (movementType)
        {
            case StockMovementTypes.StockIn:
                QuantityLabelTextBlock.Text =
                    "Quantity Received";

                QuantityHelpTextBlock.Text =
                    "This quantity will be added to the current stock.";
                break;

            case StockMovementTypes.StockOut:
                QuantityLabelTextBlock.Text =
                    "Quantity Removed";

                QuantityHelpTextBlock.Text =
                    "This quantity will be subtracted from current stock.";
                break;

            case StockMovementTypes.CustomerReturn:
                QuantityLabelTextBlock.Text =
                    "Returned Quantity";

                QuantityHelpTextBlock.Text =
                    "This quantity will be added back to stock.";
                break;

            case StockMovementTypes.StockTake:
                QuantityLabelTextBlock.Text =
                    "Physical Stock Count";

                QuantityHelpTextBlock.Text =
                    "Enter the actual quantity physically counted. " +
                    "The system stock will be replaced with this value.";
                break;

            default:
                QuantityLabelTextBlock.Text =
                    "Quantity";

                QuantityHelpTextBlock.Text =
                    "Enter the quantity involved in the movement.";
                break;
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

        List<StockMovement> filteredHistory;

        if (string.IsNullOrWhiteSpace(searchText))
        {
            filteredHistory =
                _stockHistory;
        }
        else
        {
            filteredHistory = _stockHistory
                .Where(movement =>
                    ContainsText(
                        movement.Product?.Name,
                        searchText) ||

                    ContainsText(
                        movement.MovementType,
                        searchText) ||

                    ContainsText(
                        movement.Reason,
                        searchText) ||

                    ContainsText(
                        movement.User?.FullName,
                        searchText) ||

                    movement.Quantity
                    .ToString()
                    .Contains(
                        searchText,
                        StringComparison.OrdinalIgnoreCase) ||

                    movement.PreviousStock
                    .ToString()
                    .Contains(
                        searchText,
                        StringComparison.OrdinalIgnoreCase) ||

                    movement.NewStock
                        .ToString()
                        .Contains(
                            searchText,
                            StringComparison.OrdinalIgnoreCase))
                                    .ToList();
                            }

                    StockHistoryDataGrid.ItemsSource =
                        filteredHistory;

                    RecordCountTextBlock.Text =
                        filteredHistory.Count == 1
                            ? "1 record"
                            : $"{filteredHistory.Count:N0} records";
    }

    private static bool ContainsText(
        string? value,
        string searchText)
    {
        return value?.Contains(
            searchText,
            StringComparison.OrdinalIgnoreCase) == true;
    }

    private void ClearControls()
    {
        QuantityTextBox.Clear();
        ReasonTextBox.Clear();

        ProductComboBox.SelectedIndex =
            -1;

        MovementTypeComboBox.SelectedIndex =
            0;

        SelectedProductStockTextBlock.Text =
            "Current stock: —";

        OperationStatusTextBlock.Text =
            "Ready";

        UpdateMovementInstructions();

        ProductComboBox.Focus();
    }
    private void ProductComboBox_KeyDown(
    object sender,
    KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;

        MovementTypeComboBox.Focus();
    }

    private void MovementTypeComboBox_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;

        QuantityTextBox.Focus();
        QuantityTextBox.SelectAll();
    }

    private void QuantityTextBox_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;

        ReasonTextBox.Focus();
        ReasonTextBox.SelectAll();
    }

    private void ReasonTextBox_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;

        SaveMovementButton.Focus();
    }
}