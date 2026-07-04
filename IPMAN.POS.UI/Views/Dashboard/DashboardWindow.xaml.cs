using Microsoft.Extensions.DependencyInjection;
using IPMAN.Application.Services;
using System.Windows;

namespace IPMAN.POS.UI.Views.Dashboard;

public partial class DashboardWindow : Window
{
    private readonly IDashboardService _dashboardService;

    public DashboardWindow(IDashboardService dashboardService)
    {
        InitializeComponent();

        _dashboardService = dashboardService;

        LoadDashboard();
    }

    private async void LoadDashboard()
    {
        CategoryCountTextBlock.Text =
            (await _dashboardService.GetCategoryCountAsync()).ToString();
    }

    private void CategoriesButton_Click(object sender, RoutedEventArgs e)
    {
        var categoryWindow = App.AppHost.Services
            .GetRequiredService<Categories.CategoryWindow>();

        categoryWindow.ShowDialog();

        // Refresh the dashboard after the category window closes
        LoadDashboard();
    }
    private void ProductsButton_Click(object sender, RoutedEventArgs e)
    {
        var productWindow = App.AppHost.Services
            .GetRequiredService<Products.ProductWindow>();

        productWindow.ShowDialog();
    }
    private void InventoryButton_Click(object sender, RoutedEventArgs e)
    {
        var inventoryWindow = App.AppHost.Services
            .GetRequiredService<Inventory.InventoryWindow>();

        inventoryWindow.ShowDialog();
    }
    private void POSButton_Click(object sender, RoutedEventArgs e)
    {
        var posWindow = App.AppHost.Services
            .GetRequiredService<POS.POSWindow>();

        posWindow.ShowDialog();
    }
}
