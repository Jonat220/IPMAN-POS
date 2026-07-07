using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Windows;
using System.Windows.Controls;

namespace IPMAN.POS.UI.Views.Categories;

public partial class CategoryWindow : Window
{
    private readonly ICategoryService _categoryService;
    private Category? _selectedCategory;

    public CategoryWindow(ICategoryService categoryService)
    {
        InitializeComponent();
        _categoryService = categoryService;
        LoadCategories();
    }

    private async void LoadCategories()
    {
        var categories = await _categoryService.GetAllAsync();

        string searchText = SearchTextBox.Text.Trim().ToLower();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            categories = categories
                .Where(c => c.Name.ToLower().Contains(searchText))
                .ToList();
        }

        CategoriesDataGrid.ItemsSource = categories;
    }

    private async void AddButton_Click(object sender, RoutedEventArgs e)
    {
        string name = CategoryNameTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Please enter category name.");
            return;
        }

        try
        {
            await _categoryService.AddAsync(name);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Duplicate Category",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        CategoryNameTextBox.Clear();
        LoadCategories();
    }

    private async void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedCategory == null)
        {
            MessageBox.Show("Please select a category.");
            return;
        }

        _selectedCategory.Name = CategoryNameTextBox.Text.Trim();

        await _categoryService.UpdateAsync(_selectedCategory);

        CategoryNameTextBox.Clear();
        _selectedCategory = null;
        LoadCategories();
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedCategory == null)
        {
            MessageBox.Show("Please select a category.");
            return;
        }

        var result = MessageBox.Show(
            $"Are you sure you want to delete '{_selectedCategory.Name}'?",
            "Confirm Delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        await _categoryService.DeleteAsync(_selectedCategory);

        CategoryNameTextBox.Clear();
        _selectedCategory = null;

        LoadCategories();
    }

    private void CategoriesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedCategory = CategoriesDataGrid.SelectedItem as Category;

        if (_selectedCategory != null)
        {
            CategoryNameTextBox.Text = _selectedCategory.Name;
        }
    }
    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        CategoryNameTextBox.Clear();
        SearchTextBox.Clear();

        CategoriesDataGrid.SelectedItem = null;
        _selectedCategory = null;

        LoadCategories();

        CategoryNameTextBox.Focus();
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        LoadCategories();
    }
}
