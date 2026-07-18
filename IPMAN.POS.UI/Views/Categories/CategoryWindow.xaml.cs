using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace IPMAN.POS.UI.Views.Categories;

public partial class CategoryWindow : Window
{
    private readonly ICategoryService _categoryService;

    private List<Category> _categories = new();
    private Category? _selectedCategory;

    private bool _isLoading;
    private bool _isSaving;

    public CategoryWindow(
        ICategoryService categoryService)
    {
        InitializeComponent();

        _categoryService = categoryService;

        Loaded += CategoryWindow_Loaded;
    }

    private async void CategoryWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= CategoryWindow_Loaded;

        await LoadCategoriesAsync();

        CategoryNameTextBox.Focus();
    }

    private async Task LoadCategoriesAsync()
    {
        if (_isLoading)
            return;

        try
        {
            _isLoading = true;
            Mouse.OverrideCursor = Cursors.Wait;

            _categories =
                await _categoryService.GetAllAsync();

            ApplySearchFilter();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Categories could not be loaded.\n\n{ex.Message}",
                "Category Load Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            Mouse.OverrideCursor = null;
            _isLoading = false;
        }
    }

    private async void AddButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isSaving)
            return;

        if (!TryGetCategoryName(
                out string categoryName))
        {
            return;
        }

        try
        {
            SetOperationState(true);

            await _categoryService.AddAsync(
                categoryName);

            MessageBox.Show(
                $"Category '{categoryName}' added successfully.",
                "Category Added",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ClearControls();

            await LoadCategoriesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Category Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            SetOperationState(false);
        }
    }

    private async void UpdateButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isSaving)
            return;

        if (_selectedCategory == null)
        {
            MessageBox.Show(
                "Please select a category to update.",
                "No Category Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        if (!TryGetCategoryName(
                out string categoryName))
        {
            return;
        }

        var categoryToUpdate = new Category
        {
            Id = _selectedCategory.Id,
            Name = categoryName,
            IsActive = _selectedCategory.IsActive
        };

        try
        {
            SetOperationState(true);

            await _categoryService.UpdateAsync(
                categoryToUpdate);

            MessageBox.Show(
                $"Category '{categoryName}' updated successfully.",
                "Category Updated",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ClearControls();

            await LoadCategoriesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Category Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            SetOperationState(false);
        }
    }

    private async void DeleteButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isSaving)
            return;

        if (_selectedCategory == null)
        {
            MessageBox.Show(
                "Please select a category to deactivate.",
                "No Category Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        var confirmation = MessageBox.Show(
            $"Deactivate '{_selectedCategory.Name}'?\n\n" +
            "The category will no longer appear in active category lists.",
            "Confirm Category Deactivation",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirmation != MessageBoxResult.Yes)
            return;

        string categoryName =
            _selectedCategory.Name;

        try
        {
            SetOperationState(true);

            await _categoryService.DeleteAsync(
                _selectedCategory);

            MessageBox.Show(
                $"Category '{categoryName}' has been deactivated.",
                "Category Deactivated",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ClearControls();

            await LoadCategoriesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Category Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            SetOperationState(false);
        }
    }

    private void CategoriesDataGrid_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        _selectedCategory =
            CategoriesDataGrid.SelectedItem
                as Category;

        bool hasSelection =
            _selectedCategory != null;

        UpdateCategoryButton.IsEnabled =
            hasSelection && !_isSaving;

        DeleteCategoryButton.IsEnabled =
            hasSelection && !_isSaving;

        if (_selectedCategory == null)
            return;

        CategoryNameTextBox.Text =
            _selectedCategory.Name;

        CategoryNameTextBox.Focus();
        CategoryNameTextBox.SelectAll();
    }

    private void ClearButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        ClearControls();
    }

    private void ClearControls()
    {
        CategoryNameTextBox.Clear();

        CategoriesDataGrid.SelectedItem =
            null;

        _selectedCategory =
            null;

        UpdateCategoryButton.IsEnabled =
            false;

        DeleteCategoryButton.IsEnabled =
            false;

        CategoryNameTextBox.Focus();
    }

    private bool TryGetCategoryName(
        out string categoryName)
    {
        categoryName =
            CategoryNameTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(
                categoryName))
        {
            ShowValidationMessage(
                "Enter the category name.");

            return false;
        }

        if (categoryName.Length < 2)
        {
            ShowValidationMessage(
                "Category name must contain at least 2 characters.");

            return false;
        }

        if (categoryName.Length > 100)
        {
            ShowValidationMessage(
                "Category name cannot exceed 100 characters.");

            return false;
        }

        return true;
    }

    private void ShowValidationMessage(
        string message)
    {
        MessageBox.Show(
            message,
            "Invalid Category",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);

        CategoryNameTextBox.Focus();
        CategoryNameTextBox.SelectAll();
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

        List<Category> filteredCategories;

        if (string.IsNullOrWhiteSpace(
                searchText))
        {
            filteredCategories =
                _categories;
        }
        else
        {
            filteredCategories =
                _categories
                    .Where(category =>
                        category.Name.Contains(
                            searchText,
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();
        }

        CategoriesDataGrid.ItemsSource =
            filteredCategories;

        CategoryCountTextBlock.Text =
            filteredCategories.Count == 1
                ? "1 category"
                : $"{filteredCategories.Count:N0} categories";
    }

    private void SetOperationState(
        bool isRunning)
    {
        _isSaving =
            isRunning;

        bool hasSelection =
            _selectedCategory != null;

        AddCategoryButton.IsEnabled =
            !isRunning;

        UpdateCategoryButton.IsEnabled =
            !isRunning && hasSelection;

        DeleteCategoryButton.IsEnabled =
            !isRunning && hasSelection;

        ClearCategoryButton.IsEnabled =
            !isRunning;

        CategoryNameTextBox.IsEnabled =
            !isRunning;

        CategoriesDataGrid.IsEnabled =
            !isRunning;

        Mouse.OverrideCursor =
            isRunning
                ? Cursors.Wait
                : null;
    }

    private void CategoryNameTextBox_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;

        if (_selectedCategory == null)
        {
            AddCategoryButton.RaiseEvent(
                new RoutedEventArgs(
                    Button.ClickEvent));
        }
        else
        {
            UpdateCategoryButton.RaiseEvent(
                new RoutedEventArgs(
                    Button.ClickEvent));
        }
    }
}