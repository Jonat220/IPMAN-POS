using IPMAN.Application.Services;
using IPMAN.Application.Common;
using System.Windows;

namespace IPMAN.POS.UI.Views.Inventory;

public partial class InventoryWindow : Window
{
    private readonly IInventoryService _inventoryService;

    public InventoryWindow(IInventoryService inventoryService)
    {
        InitializeComponent();

        _inventoryService = inventoryService;

        LoadData();
    }

    private async void LoadData()
    {
        ProductComboBox.ItemsSource = await _inventoryService.GetProductsAsync();
        ProductComboBox.DisplayMemberPath = "Name";
        ProductComboBox.SelectedValuePath = "Id";

        MovementTypeComboBox.ItemsSource = new List<string>
{
    StockMovementTypes.StockIn,
    StockMovementTypes.StockOut,
    StockMovementTypes.Adjustment,
    StockMovementTypes.CustomerReturn
};

        MovementTypeComboBox.SelectedIndex = 0;

        StockHistoryDataGrid.ItemsSource =
            await _inventoryService.GetAllStockHistoryAsync();
    }

    private async void SaveMovementButton_Click(object sender, RoutedEventArgs e)
    {
        if (ProductComboBox.SelectedItem == null)
        {
            MessageBox.Show("Please select a product.");
            return;
        }

        if (!int.TryParse(QuantityTextBox.Text, out int quantity))
        {
            MessageBox.Show("Enter a valid quantity.");
            return;
        }

        if (quantity <= 0)
        {
            MessageBox.Show("Quantity must be greater than zero.");
            return;
        }
        string movementType = MovementTypeComboBox.SelectedItem!.ToString()!;
        string reason = ReasonTextBox.Text.Trim();

        if ((movementType == StockMovementTypes.StockOut ||
             movementType == StockMovementTypes.Adjustment) &&
            string.IsNullOrWhiteSpace(reason))
        {
            MessageBox.Show("Please enter a reason for this stock movement.");
            ReasonTextBox.Focus();
            return;
        }

        try
        {
            await _inventoryService.SaveMovementAsync(
                (int)ProductComboBox.SelectedValue,
                movementType,
                quantity,
                reason);

            MessageBox.Show(
                "Stock movement saved successfully.",
                "Success",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Inventory Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        QuantityTextBox.Clear();
        ReasonTextBox.Clear();

        ProductComboBox.SelectedIndex = -1;
        MovementTypeComboBox.SelectedIndex = 0;

        ProductComboBox.Focus();

        LoadData();
    }
}