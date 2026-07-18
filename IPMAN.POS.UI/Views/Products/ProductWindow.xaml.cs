using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.POS.UI.Views.BarcodeLabels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace IPMAN.POS.UI.Views.Products;

public partial class ProductWindow : Window
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly ICompanyService _companyService;

    private Product? _selectedProduct;
    private bool _isLoadingData;
    private bool _isSavingProduct;
    public bool ShowLowStockOnlyOnLoad { get; set; }

    public ProductWindow(
        IProductService productService,
        ICategoryService categoryService,
        ICompanyService companyService)
    {
        InitializeComponent();

        _productService = productService;
        _categoryService = categoryService;
        _companyService = companyService;

        Loaded += ProductWindow_Loaded;
    }

        private void EndProductsGridEdit()
    {
        ProductsDataGrid.CommitEdit(
            DataGridEditingUnit.Cell,
            true);

        ProductsDataGrid.CommitEdit(
            DataGridEditingUnit.Row,
            true);
    
    }

    private async void ProductWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= ProductWindow_Loaded;

        await LoadDataAsync();

        BarcodeTextBox.Focus();
    }

    private async Task LoadDataAsync()
    {
        if (_isLoadingData)
            return;

        EndProductsGridEdit();

        try
        {
            _isLoadingData = true;
            IsEnabled = false;

            var categories =
                await _categoryService.GetAllAsync();

            CategoryComboBox.ItemsSource = categories;
            CategoryComboBox.DisplayMemberPath = "Name";
            CategoryComboBox.SelectedValuePath = "Id";

            ProductsDataGrid.ItemsSource =
    ShowLowStockOnlyOnLoad
        ? await _productService.GetLowStockProductsAsync()
        : await _productService.GetAllAsync();

            if (ShowLowStockOnlyOnLoad)
            {
                Title = "Product Management - Low Stock";

                SearchTextBox.Clear();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Product information could not be loaded.\n\n{ex.Message}",
                "Product Load Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            IsEnabled = true;
            _isLoadingData = false;
        }
    }

    private async void AddButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (_isSavingProduct)
            return;

        if (!ValidateProductInput(
                out decimal costPrice,
                out decimal sellingPrice,
                out int stockQuantity,
                out int reorderLevel))
        {
            return;
        }

        var product = new Product
        {
            Barcode = BarcodeTextBox.Text.Trim(),
            Name = ProductNameTextBox.Text.Trim(),
            CategoryId = (int)CategoryComboBox.SelectedValue,
            CostPrice = costPrice,
            SellingPrice = sellingPrice,
            QuantityInStock = stockQuantity,
            ReorderLevel = reorderLevel,
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        try
        {
            SetProductOperationState(true);

            await _productService.AddAsync(product);

            MessageBox.Show(
                $"Product '{product.Name}' added successfully.",
                "Product Added",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ClearControls();
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Product Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            SetProductOperationState(false);
        }
    }

    private async void UpdateButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (_isSavingProduct)
            return;

        if (_selectedProduct == null)
        {
            MessageBox.Show(
                "Please select a product to update.",
                "No Product Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        if (!ValidateProductInput(
                out decimal costPrice,
                out decimal sellingPrice,
                out _,
                out int reorderLevel))
        {
            return;
        }

        _selectedProduct.Barcode =
            BarcodeTextBox.Text.Trim();

        _selectedProduct.Name =
            ProductNameTextBox.Text.Trim();

        _selectedProduct.CategoryId =
            (int)CategoryComboBox.SelectedValue;

        _selectedProduct.CostPrice =
            costPrice;

        _selectedProduct.SellingPrice =
            sellingPrice;

        _selectedProduct.ReorderLevel =
            reorderLevel;

        try
        {
            SetProductOperationState(true);

            await _productService.UpdateAsync(
                _selectedProduct);

            string productName =
                _selectedProduct.Name;

            MessageBox.Show(
                $"Product '{productName}' updated successfully.",
                "Product Updated",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ClearControls();
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Product Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            SetProductOperationState(false);
        }
    }

    private async void DeleteButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (_isSavingProduct)
            return;

        if (_selectedProduct == null)
        {
            MessageBox.Show(
                "Please select a product.",
                "No Product Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        var result = MessageBox.Show(
            $"Deactivate '{_selectedProduct.Name}'?\n\n" +
            "The product will no longer appear in active product lists.",
            "Confirm Product Deactivation",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
            return;

        string productName =
            _selectedProduct.Name;

        try
        {
            SetProductOperationState(true);

            await _productService.DeleteAsync(
                _selectedProduct);

            MessageBox.Show(
                $"'{productName}' has been deactivated.",
                "Product Deactivated",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ClearControls();
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Product Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            SetProductOperationState(false);
        }
    }

    private void ClearButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        ClearControls();
    }

    private void ProductsDataGrid_SelectionChanged(
    object sender,
    SelectionChangedEventArgs e)
    {
        _selectedProduct =
            ProductsDataGrid.SelectedItem as Product;

        bool hasSelection =
            _selectedProduct != null;

        UpdateProductButton.IsEnabled =
            hasSelection && !_isSavingProduct;

        DeleteProductButton.IsEnabled =
            hasSelection && !_isSavingProduct;

        PrintBarcodeButton.IsEnabled =
            hasSelection && !_isSavingProduct;

        if (_selectedProduct == null)
            return;

        BarcodeTextBox.Text =
            _selectedProduct.Barcode;

        ProductNameTextBox.Text =
            _selectedProduct.Name;

        CategoryComboBox.SelectedValue =
            _selectedProduct.CategoryId;

        CostPriceTextBox.Text =
            _selectedProduct.CostPrice.ToString("0.00");

        SellingPriceTextBox.Text =
            _selectedProduct.SellingPrice.ToString("0.00");

        StockQuantityTextBox.Text =
            _selectedProduct.QuantityInStock.ToString();

        ReorderLevelTextBox.Text =
            _selectedProduct.ReorderLevel.ToString();

        StockQuantityTextBox.IsEnabled =
            false;

        StockQuantityTextBox.ToolTip =
            "Use Inventory Management to change stock for an existing product.";
    }

    private bool ValidateProductInput(
        out decimal costPrice,
        out decimal sellingPrice,
        out int stockQuantity,
        out int reorderLevel)
    {
        costPrice = 0;
        sellingPrice = 0;
        stockQuantity = 0;
        reorderLevel = 0;

        string barcode =
            BarcodeTextBox.Text.Trim();

        string productName =
            ProductNameTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(barcode))
        {
            ShowValidationMessage(
                "Scan, enter, or generate a barcode.",
                "Barcode Required",
                BarcodeTextBox);

            return false;
        }

        if (barcode.Length < 4)
        {
            ShowValidationMessage(
                "Barcode must contain at least 4 characters.",
                "Invalid Barcode",
                BarcodeTextBox);

            return false;
        }

        if (barcode.Length > 50)
        {
            ShowValidationMessage(
                "Barcode cannot exceed 50 characters.",
                "Invalid Barcode",
                BarcodeTextBox);

            return false;
        }

        if (string.IsNullOrWhiteSpace(productName))
        {
            ShowValidationMessage(
                "Enter the product name.",
                "Product Name Required",
                ProductNameTextBox);

            return false;
        }

        if (productName.Length < 2)
        {
            ShowValidationMessage(
                "Product name must contain at least 2 characters.",
                "Invalid Product Name",
                ProductNameTextBox);

            return false;
        }

        if (productName.Length > 150)
        {
            ShowValidationMessage(
                "Product name cannot exceed 150 characters.",
                "Invalid Product Name",
                ProductNameTextBox);

            return false;
        }

        if (CategoryComboBox.SelectedValue is not int categoryId ||
            categoryId <= 0)
        {
            MessageBox.Show(
                "Select a valid category.",
                "Category Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            CategoryComboBox.Focus();
            return false;
        }

        if (!decimal.TryParse(
                CostPriceTextBox.Text.Trim(),
                out costPrice))
        {
            ShowValidationMessage(
                "Enter a valid cost price.",
                "Invalid Cost Price",
                CostPriceTextBox);

            return false;
        }

        if (!decimal.TryParse(
                SellingPriceTextBox.Text.Trim(),
                out sellingPrice))
        {
            ShowValidationMessage(
                "Enter a valid selling price.",
                "Invalid Selling Price",
                SellingPriceTextBox);

            return false;
        }

        if (!int.TryParse(
                StockQuantityTextBox.Text.Trim(),
                out stockQuantity))
        {
            ShowValidationMessage(
                "Enter a valid stock quantity.",
                "Invalid Stock Quantity",
                StockQuantityTextBox);

            return false;
        }

        if (!int.TryParse(
                ReorderLevelTextBox.Text.Trim(),
                out reorderLevel))
        {
            ShowValidationMessage(
                "Enter a valid reorder level.",
                "Invalid Reorder Level",
                ReorderLevelTextBox);

            return false;
        }

        if (costPrice < 0)
        {
            ShowValidationMessage(
                "Cost price cannot be negative.",
                "Invalid Cost Price",
                CostPriceTextBox);

            return false;
        }

        if (sellingPrice <= 0)
        {
            ShowValidationMessage(
                "Selling price must be greater than zero.",
                "Invalid Selling Price",
                SellingPriceTextBox);

            return false;
        }

        if (stockQuantity < 0)
        {
            ShowValidationMessage(
                "Stock quantity cannot be negative.",
                "Invalid Stock Quantity",
                StockQuantityTextBox);

            return false;
        }

        if (reorderLevel < 0)
        {
            ShowValidationMessage(
                "Reorder level cannot be negative.",
                "Invalid Reorder Level",
                ReorderLevelTextBox);

            return false;
        }

        if (reorderLevel > 1_000_000)
        {
            ShowValidationMessage(
                "Reorder level is unreasonably high.",
                "Invalid Reorder Level",
                ReorderLevelTextBox);

            return false;
        }

        if (stockQuantity > 10_000_000)
        {
            ShowValidationMessage(
                "Stock quantity is unreasonably high.",
                "Invalid Stock Quantity",
                StockQuantityTextBox);

            return false;
        }

        if (sellingPrice < costPrice)
        {
            var result = MessageBox.Show(
                "The selling price is lower than the cost price.\n\n" +
                "This product may be sold at a loss. Continue?",
                "Selling Below Cost",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
            {
                SellingPriceTextBox.Focus();
                SellingPriceTextBox.SelectAll();
                return false;
            }
        }

        return true;
    }

    private static void ShowValidationMessage(
        string message,
        string title,
        TextBox textBox)
    {
        MessageBox.Show(
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Warning);

        textBox.Focus();
        textBox.SelectAll();
    }

    private void ClearControls()
    {
        BarcodeTextBox.Clear();
        ProductNameTextBox.Clear();
        CostPriceTextBox.Clear();
        SellingPriceTextBox.Clear();
        StockQuantityTextBox.Clear();
        ReorderLevelTextBox.Clear();

        CategoryComboBox.SelectedIndex =
            -1;

        ProductsDataGrid.SelectedItem =
            null;

        StockQuantityTextBox.IsEnabled =
            true;

        StockQuantityTextBox.ToolTip =
            null;

        _selectedProduct =
            null;

        UpdateProductButton.IsEnabled =
            false;

        DeleteProductButton.IsEnabled =
            false;

        PrintBarcodeButton.IsEnabled =
            false;

        BarcodeTextBox.Focus();
    }
    private void SetProductOperationState(
    bool isRunning)
    {
        _isSavingProduct =
            isRunning;

        bool hasSelection =
            _selectedProduct != null;

        AddProductButton.IsEnabled =
            !isRunning;

        GenerateBarcodeButton.IsEnabled =
            !isRunning;

        ClearProductButton.IsEnabled =
            !isRunning;

        UpdateProductButton.IsEnabled =
            !isRunning && hasSelection;

        DeleteProductButton.IsEnabled =
            !isRunning && hasSelection;

        PrintBarcodeButton.IsEnabled =
            !isRunning && hasSelection;

        ProductsDataGrid.IsEnabled =
            !isRunning;

        Mouse.OverrideCursor =
            isRunning
                ? Cursors.Wait
                : null;
    }

    private static string GenerateBarcode()
    {
        return DateTime.Now
            .ToString("yyMMddHHmmssfff");
    }

    private async void SearchTextBox_TextChanged(
     object sender,
     TextChangedEventArgs e)
    {
        try
        {
            string searchText =
                SearchTextBox.Text.Trim();

            if (ShowLowStockOnlyOnLoad)
            {
                var lowStockProducts =
                    await _productService.GetLowStockProductsAsync();

                ProductsDataGrid.ItemsSource =
                    string.IsNullOrWhiteSpace(searchText)
                        ? lowStockProducts
                        : lowStockProducts
                            .Where(product =>
                                product.Name.Contains(
                                    searchText,
                                    StringComparison.OrdinalIgnoreCase) ||

                                product.Barcode.Contains(
                                    searchText,
                                    StringComparison.OrdinalIgnoreCase) ||

                                (product.Category?.Name?.Contains(
                                    searchText,
                                    StringComparison.OrdinalIgnoreCase) ?? false))
                            .ToList();

                return;
            }

            EndProductsGridEdit();

            ProductsDataGrid.ItemsSource =
                string.IsNullOrWhiteSpace(searchText)
                    ? await _productService.GetAllAsync()
                    : await _productService.SearchAsync(searchText);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Products could not be searched.\n\n{ex.Message}",
                "Search Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void GenerateBarcodeButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        BarcodeTextBox.Text =
            GenerateBarcode();

        BarcodeTextBox.Focus();
        BarcodeTextBox.CaretIndex =
            BarcodeTextBox.Text.Length;
    }

    private void PrintBarcodeButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (ProductsDataGrid.SelectedItem
            is not Product product)
        {
            MessageBox.Show(
                "Please select a product first.",
                "No Product Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        if (string.IsNullOrWhiteSpace(product.Barcode))
        {
            MessageBox.Show(
                "The selected product does not have a barcode.",
                "Barcode Missing",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        var window = new BarcodeLabelWindow(
            product,
            _companyService)
        {
            Owner = this
        };

        window.ShowDialog();
    }
    private void BarcodeTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            ProductNameTextBox.Focus();
    }

    private void ProductNameTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            CategoryComboBox.Focus();
    }

    private void CostPriceTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            SellingPriceTextBox.Focus();
    }

    private void SellingPriceTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            StockQuantityTextBox.Focus();
    }

    private void StockQuantityTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            ReorderLevelTextBox.Focus();
    }

    private void ReorderLevelTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            AddProductButton.Focus();
    }
    private void CategoryComboBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            CostPriceTextBox.Focus();
    }

}