using IPMAN.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using IPMAN.POS.UI.Views;

namespace IPMAN.POS.UI.Views.Dashboard;

public partial class DashboardWindow : Window
{
    private readonly IDashboardService _dashboardService;
    private readonly UserSession _userSession;

    public DashboardWindow(
        IDashboardService dashboardService,
        UserSession userSession)
    {
        InitializeComponent();

        _dashboardService = dashboardService;
        _userSession = userSession;

        LoadDashboard();
        LoadWelcomeMessage();
        ApplyRolePermissions();
    }

    private async void LoadDashboard()
    {
        CategoryCountTextBlock.Text =
            (await _dashboardService.GetCategoryCountAsync()).ToString();

        TodaySalesTextBlock.Text =
            $"GH₵{await _dashboardService.GetTodaySalesAsync():N2}";

        TodayTransactionsTextBlock.Text =
            (await _dashboardService.GetTodayTransactionCountAsync()).ToString();

        TodayItemsSoldTextBlock.Text =
            (await _dashboardService.GetTodayItemsSoldAsync()).ToString();

        BestSellingProductTextBlock.Text =
            await _dashboardService.GetBestSellingProductAsync();

        LowStockListBox.ItemsSource =
            await _dashboardService.GetLowStockProductsAsync();
    }

    #region Permission Helpers

    private bool CanManageOperations()
    {
        return _userSession.IsAdministrator || _userSession.IsManager;
    }

    private bool CanManageUsers()
    {
        return _userSession.IsAdministrator;
    }

    private void ShowAccessDenied()
    {
        MessageBox.Show(
            "Access denied. You do not have permission to access this module.",
            "Access Denied",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    #endregion

    #region Navigation

    private void CategoriesButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CanManageOperations())
        {
            ShowAccessDenied();
            return;
        }

        var categoryWindow = App.AppHost.Services
            .GetRequiredService<Categories.CategoryWindow>();

        categoryWindow.ShowDialog();

        LoadDashboard();
    }

    private void ProductsButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CanManageOperations())
        {
            ShowAccessDenied();
            return;
        }

        var productWindow = App.AppHost.Services
            .GetRequiredService<Products.ProductWindow>();

        productWindow.ShowDialog();
    }

    private void InventoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CanManageOperations())
        {
            ShowAccessDenied();
            return;
        }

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

    private void SalesHistoryButton_Click(object sender, RoutedEventArgs e)
    {
        var salesHistoryWindow = App.AppHost.Services
            .GetRequiredService<IPMAN.POS.UI.Views.Sales.SalesHistoryWindow>();

        salesHistoryWindow.ShowDialog();
    }

    private void ReportsButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CanManageOperations())
        {
            ShowAccessDenied();
            return;
        }

        var reportsWindow = App.AppHost.Services
            .GetRequiredService<Reports.ReportsWindow>();

        reportsWindow.ShowDialog();
    }

    private void UsersButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CanManageUsers())
        {
            ShowAccessDenied();
            return;
        }

        var usersWindow = App.AppHost.Services
            .GetRequiredService<Users.UserManagementWindow>();

        usersWindow.ShowDialog();
    }

    #endregion

    #region Dashboard

    private void LoadWelcomeMessage()
    {
        if (_userSession.CurrentUser == null)
            return;

        string greeting;

        int hour = DateTime.Now.Hour;

        if (hour < 12)
            greeting = "Good Morning";
        else if (hour < 17)
            greeting = "Good Afternoon";
        else
            greeting = "Good Evening";

        WelcomeTextBlock.Text =
            $"{greeting}, {_userSession.CurrentUser.FullName} 👋";
    }

    private void ApplyRolePermissions()
    {
        if (_userSession.IsAdministrator)
            return;

        if (_userSession.IsManager)
        {
            SidebarUsersButton.Visibility = Visibility.Collapsed;
            SidebarSettingsButton.Visibility = Visibility.Collapsed;
            return;
        }

        if (_userSession.IsCashier)
        {
            // Sidebar
            SidebarProductsButton.Visibility = Visibility.Collapsed;
            SidebarCategoriesButton.Visibility = Visibility.Collapsed;
            SidebarInventoryButton.Visibility = Visibility.Collapsed;
            SidebarUsersButton.Visibility = Visibility.Collapsed;
            SidebarSettingsButton.Visibility = Visibility.Collapsed;
            SidebarSuppliersButton.Visibility = Visibility.Collapsed;

            // Quick Actions
            QuickProductsButton.Visibility = Visibility.Collapsed;
            QuickCategoriesButton.Visibility = Visibility.Collapsed;
            QuickInventoryButton.Visibility = Visibility.Collapsed;
            QuickReportsButton.Visibility = Visibility.Collapsed;
        }
    }
    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "Are you sure you want to logout?",
            "Logout",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        // Clear the current session
        _userSession.CurrentUser = null;

        // Return to login
        var loginWindow = App.AppHost.Services
            .GetRequiredService<IPMAN.POS.UI.Views.LoginWindow>();

        loginWindow.Show();

        Close();
    }
    private void SuppliersButton_Click(object sender, RoutedEventArgs e)
    {
        var supplierWindow = App.AppHost.Services
            .GetRequiredService<Views.Suppliers.SupplierWindow>();

        supplierWindow.ShowDialog();
    }

    #endregion
}