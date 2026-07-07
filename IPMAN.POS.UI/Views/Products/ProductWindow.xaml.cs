using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Windows;
using System.Windows.Controls;

namespace IPMAN.POS.UI.Views.Products;

public partial class ProductWindow : Window
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private Product? _selectedProduct;

    public ProductWindow(IProductService productService, ICategoryService categoryService)
    {
        InitializeComponent();

        _productService = productService;
        _categoryService = categoryService;

        LoadData();
        BarcodeTextBox.Text = GenerateBarcode();
    }

    private async void LoadData()
    {
        CategoryComboBox.ItemsSource = await _categoryService.GetAllAsync();
        CategoryComboBox.DisplayMemberPath = "Name";
        CategoryComboBox.SelectedValuePath = "Id";

        ProductsDataGrid.ItemsSource = await _productService.GetAllAsync();
    }

    private async void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateProductInput(out decimal costPrice, out decimal sellingPrice, out int stockQuantity, out int reorderLevel))
            return;

        if (await _productService.BarcodeExistsAsync(BarcodeTextBox.Text.Trim()))
        {
            MessageBox.Show("A product with this barcode already exists.", "Duplicate Barcode",
                MessageBoxButton.OK, MessageBoxImage.Warning);

            BarcodeTextBox.Focus();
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

        await _productService.AddAsync(product);

        MessageBox.Show($"Product '{product.Name}' added successfully.", "Success",
            MessageBoxButton.OK, MessageBoxImage.Information);

        ClearControls();
        LoadData();
    }

    private async void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedProduct == null)
        {
            MessageBox.Show("Please select a product.");
            return;
        }

        if (!ValidateProductInput(out decimal costPrice, out decimal sellingPrice, out int stockQuantity, out int reorderLevel))
            return;

        if (await _productService.BarcodeExistsAsync(
        BarcodeTextBox.Text.Trim(),
        _selectedProduct.Id))
        {
            MessageBox.Show("Another product already uses this barcode.",
                "Duplicate Barcode",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            BarcodeTextBox.Focus();
            return;
        }

        _selectedProduct.Barcode = BarcodeTextBox.Text.Trim();
        _selectedProduct.Name = ProductNameTextBox.Text.Trim();
        _selectedProduct.CategoryId = (int)CategoryComboBox.SelectedValue;
        _selectedProduct.CostPrice = costPrice;
        _selectedProduct.SellingPrice = sellingPrice;
        _selectedProduct.QuantityInStock = stockQuantity;
        _selectedProduct.ReorderLevel = reorderLevel;

        await _productService.UpdateAsync(_selectedProduct);

        MessageBox.Show($"Product '{_selectedProduct.Name}' updated successfully.", "Success",
            MessageBoxButton.OK, MessageBoxImage.Information);

        ClearControls();
        LoadData();
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedProduct == null)
        {
            MessageBox.Show("Please select a product.", "No Selection",
                MessageBoxButton.OK, MessageBoxImage.Information);

            return;
        }

        var result = MessageBox.Show(
            $"Are you sure you want to delete '{_selectedProduct.Name}'?",
            "Delete Product",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        string productName = _selectedProduct.Name;

        await _productService.DeleteAsync(_selectedProduct);

        MessageBox.Show($"'{productName}' has been deleted.", "Product Deleted",
            MessageBoxButton.OK, MessageBoxImage.Information);

        ClearControls();
        LoadData();
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        ClearControls();
    }

    private void ProductsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedProduct = ProductsDataGrid.SelectedItem as Product;

        if (_selectedProduct != null)
        {
            BarcodeTextBox.Text = _selectedProduct.Barcode;
            ProductNameTextBox.Text = _selectedProduct.Name;
            CategoryComboBox.SelectedValue = _selectedProduct.CategoryId;
            CostPriceTextBox.Text = _selectedProduct.CostPrice.ToString();
            SellingPriceTextBox.Text = _selectedProduct.SellingPrice.ToString();
            StockQuantityTextBox.Text = _selectedProduct.QuantityInStock.ToString();
            ReorderLevelTextBox.Text = _selectedProduct.ReorderLevel.ToString();
        }
    }

    private bool ValidateProductInput(out decimal costPrice, out decimal sellingPrice, out int stockQuantity, out int reorderLevel)
    {
        costPrice = 0;
        sellingPrice = 0;
        stockQuantity = 0;
        reorderLevel = 0;

        if (string.IsNullOrWhiteSpace(ProductNameTextBox.Text))
        {
            MessageBox.Show("Enter product name.");
            return false;
        }

        if (CategoryComboBox.SelectedItem == null)
        {
            MessageBox.Show("Select a category.");
            return false;
        }

        if (!decimal.TryParse(CostPriceTextBox.Text, out costPrice))
        {
            MessageBox.Show("Enter a valid Cost Price.");
            return false;
        }

        if (!decimal.TryParse(SellingPriceTextBox.Text, out sellingPrice))
        {
            MessageBox.Show("Enter a valid Selling Price.");
            return false;
        }

        if (!int.TryParse(StockQuantityTextBox.Text, out stockQuantity))
        {
            MessageBox.Show("Enter a valid Stock Quantity.");
            return false;
        }

        if (!int.TryParse(ReorderLevelTextBox.Text, out reorderLevel))
        {
            MessageBox.Show("Enter a valid Reorder Level.");
            return false;
        }
        if (costPrice < 0)
        {
            MessageBox.Show("Cost Price cannot be negative.");
            return false;
        }

        if (sellingPrice < 0)
        {
            MessageBox.Show("Selling Price cannot be negative.");
            return false;
        }

        if (stockQuantity < 0)
        {
            MessageBox.Show("Stock Quantity cannot be negative.");
            return false;
        }

        if (reorderLevel < 0)
        {
            MessageBox.Show("Reorder Level cannot be negative.");
            return false;
        }

        if (sellingPrice < costPrice)
        {
            var result = MessageBox.Show(
                "Selling price is lower than cost price. This product may be sold at a loss.\n\nDo you want to continue?",
                "Selling Below Cost",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return false;
        }

        return true;
    }

    private void ClearControls()
    {
        BarcodeTextBox.Text = GenerateBarcode();

        ProductNameTextBox.Clear();
        CostPriceTextBox.Clear();
        SellingPriceTextBox.Clear();
        StockQuantityTextBox.Clear();
        ReorderLevelTextBox.Clear();

        CategoryComboBox.SelectedIndex = -1;
        ProductsDataGrid.SelectedItem = null;
        _selectedProduct = null;

        ProductNameTextBox.Focus();

        SearchTextBox.Clear();
    }

    private string GenerateBarcode()
    {
        return DateTime.Now.ToString("yyMMddHHmmssfff");
    }

    private async void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        string searchText = SearchTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(searchText))
        {
            ProductsDataGrid.ItemsSource = await _productService.GetAllAsync();
            return;
        }

        ProductsDataGrid.ItemsSource = await _productService.SearchAsync(searchText);
    }
}