using IPMAN.Application.Services;
using IPMAN.POS.UI.Utilities;
using IPMAN.POS.UI.Views;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;

namespace IPMAN.POS.UI.Views.Dashboard;

public partial class DashboardWindow : Window
{
    private readonly IDashboardService _dashboardService;
    private readonly UserSession _userSession;
    private readonly DispatcherTimer _clockTimer;

    private bool _isLoadingDashboard;

    public DashboardWindow(
        IDashboardService dashboardService,
        UserSession userSession)
    {
        InitializeComponent();

        _dashboardService = dashboardService;
        _userSession = userSession;

        _clockTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };

        _clockTimer.Tick += ClockTimer_Tick;
        _clockTimer.Start();

        Closed += DashboardWindow_Closed;
        Loaded += DashboardWindow_Loaded;

        LoadStatusBar();
        LoadWelcomeMessage();
        ApplyRolePermissions();
    }

    private async void DashboardWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= DashboardWindow_Loaded;

        await LoadDashboardAsync();
    }

    private async Task LoadDashboardAsync()
    {
        if (_isLoadingDashboard)
            return;

        try
        {
            _isLoadingDashboard = true;

            StatusTextBlock.Text = "🟡 Loading...";
            DatabaseStatusTextBlock.Text = "Database: Checking...";

            ProductCountTextBlock.Text =
                (await _dashboardService.GetProductCountAsync())
                .ToString("N0");

            int lowStockCount =
                await _dashboardService.GetLowStockCountAsync();

            UpdateInventoryHealth(lowStockCount);

            decimal todaySales =
                await _dashboardService.GetTodaySalesAsync();

            TodaySalesTextBlock.Text =
                $"GH₵{todaySales:N2}";

            int transactions =
                await _dashboardService
                    .GetTodayTransactionCountAsync();

            TodayTransactionsTextBlock.Text =
                transactions.ToString("N0");

            BestSellingProductTextBlock.Text =
                await _dashboardService
                    .GetBestSellingProductAsync();

            LowStockListBox.ItemsSource =
                await _dashboardService
                    .GetLowStockProductsAsync();

            await LoadChartsAsync();

            StatusTextBlock.Text = "🟢 Ready";
            DatabaseStatusTextBlock.Text =
                "Database: Connected";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = "🔴 Error";

            DatabaseStatusTextBlock.Text =
                "Database: Connection failed";

            MessageBox.Show(
                $"Dashboard information could not be loaded.\n\n{ex.Message}",
                "Dashboard Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            _isLoadingDashboard = false;
        }
    }

    private void UpdateInventoryHealth(
        int lowStockCount)
    {
        LowStockCountTextBlock.Text =
            lowStockCount.ToString("N0");

        if (lowStockCount == 0)
        {
            InventoryHealthTextBlock.Text =
                "🟢 Inventory healthy";

            InventoryHealthTextBlock.Foreground =
                System.Windows.Media.Brushes.Green;

            ViewLowStockButton.IsEnabled = false;
            return;
        }

        InventoryHealthTextBlock.Text =
            lowStockCount == 1
                ? "🔴 1 product needs attention"
                : $"🔴 {lowStockCount:N0} products need attention";

        InventoryHealthTextBlock.Foreground =
            System.Windows.Media.Brushes.DarkRed;

        ViewLowStockButton.IsEnabled = true;
    }

    #region Status Bar

    private void LoadStatusBar()
    {
        var currentUser =
            _userSession.CurrentUser;

        string fullName =
            currentUser?.FullName ?? "Unknown User";

        string roleName =
            GetCurrentRoleName();

        LoggedInUserTextBlock.Text =
            $"User: {fullName} ({roleName})";

        Version? version = Assembly
            .GetExecutingAssembly()
            .GetName()
            .Version;

        VersionTextBlock.Text =
            version == null
                ? "Version 1.0.0"
                : $"Version {version.Major}." +
                  $"{version.Minor}." +
                  $"{version.Build}";

        UpdateClock();
    }

    private string GetCurrentRoleName()
    {
        if (_userSession.IsAdministrator)
            return "Administrator";

        if (_userSession.IsManager)
            return "Manager";

        if (_userSession.IsCashier)
            return "Cashier";

        return _userSession.CurrentUser?.Role?.Name
               ?? "Unknown Role";
    }

    private void ClockTimer_Tick(
        object? sender,
        EventArgs e)
    {
        UpdateClock();
    }

    private void UpdateClock()
    {
        DateTimeTextBlock.Text =
            DateTime.Now.ToString(
                "ddd, dd MMM yyyy  hh:mm:ss tt");
    }

    private void DashboardWindow_Closed(
        object? sender,
        EventArgs e)
    {
        _clockTimer.Stop();

        _clockTimer.Tick -=
            ClockTimer_Tick;

        Closed -=
            DashboardWindow_Closed;
    }

    #endregion

    #region Permission Helpers

    private bool CanManageOperations()
    {
        return _userSession.IsAdministrator ||
               _userSession.IsManager;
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

    private async void CategoriesButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!CanManageOperations())
        {
            ShowAccessDenied();
            return;
        }

        try
        {
            var categoryWindow =
                    ScopedWindow.Create<
                    Categories.CategoryWindow>(
                    App.AppHost.Services);

            categoryWindow.Owner = this;
            categoryWindow.ShowDialog();

            await LoadDashboardAsync();
        }
        catch (Exception ex)
        {
            ShowNavigationError(
                "Categories",
                ex);
        }
    }

    private async void ProductsButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!CanManageOperations())
        {
            ShowAccessDenied();
            return;
        }

        try
        {
            var productWindow =
    ScopedWindow.Create<
        Products.ProductWindow>(
        App.AppHost.Services);

            productWindow.Owner = this;
            productWindow.ShowDialog();

            await LoadDashboardAsync();
        }
        catch (Exception ex)
        {
            ShowNavigationError(
                "Products",
                ex);
        }
    }

    private async void POSButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        try
        {
            var posWindow =
    ScopedWindow.Create<
        POS.POSWindow>(
        App.AppHost.Services);

            posWindow.Owner = this;
            posWindow.ShowDialog();

            await LoadDashboardAsync();
        }
        catch (Exception ex)
        {
            ShowNavigationError(
                "Point of Sale",
                ex);
        }
    }

    private async void InventoryButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!CanManageOperations())
        {
            ShowAccessDenied();
            return;
        }

        try
        {
            var inventoryWindow =
    ScopedWindow.Create<
        Inventory.InventoryWindow>(
        App.AppHost.Services);

            inventoryWindow.Owner = this;
            inventoryWindow.ShowDialog();

            await LoadDashboardAsync();
        }
        catch (Exception ex)
        {
            ShowNavigationError(
                "Inventory",
                ex);
        }
    }

    private void SuppliersButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!CanManageOperations())
        {
            ShowAccessDenied();
            return;
        }

        try
        {
            var supplierWindow =
     ScopedWindow.Create<
         Suppliers.SupplierWindow>(
         App.AppHost.Services);

            supplierWindow.Owner = this;
            supplierWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            ShowNavigationError(
                "Suppliers",
                ex);
        }
    }

    private void SalesHistoryButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        try
        {
            var salesHistoryWindow =
     ScopedWindow.Create<
         Sales.SalesHistoryWindow>(
         App.AppHost.Services);

            salesHistoryWindow.Owner = this;
            salesHistoryWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            ShowNavigationError(
                "Sales History",
                ex);
        }
    }

    private void ReportsButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!CanManageOperations())
        {
            ShowAccessDenied();
            return;
        }

        try
        {
            var reportsWindow =
    ScopedWindow.Create<
        Reports.ReportsWindow>(
        App.AppHost.Services);

            reportsWindow.Owner = this;
            reportsWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            ShowNavigationError(
                "Reports",
                ex);
        }
    }

    private void UsersButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!CanManageUsers())
        {
            ShowAccessDenied();
            return;
        }

        try
        {
            var usersWindow =
    ScopedWindow.Create<
        Users.UserManagementWindow>(
        App.AppHost.Services);

            usersWindow.Owner = this;
            usersWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            ShowNavigationError(
                "User Management",
                ex);
        }
    }

    private void SettingsButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!_userSession.IsAdministrator)
        {
            ShowAccessDenied();
            return;
        }

        try
        {
            var settingsWindow =
    ScopedWindow.Create<
        Settings.CompanySettingsWindow>(
        App.AppHost.Services);

            settingsWindow.Owner = this;
            settingsWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            ShowNavigationError(
                "Settings",
                ex);
        }
    }

    private void AboutButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        try
        {
            var aboutWindow =
    ScopedWindow.Create<
        About.AboutWindow>(
        App.AppHost.Services);

            aboutWindow.Owner = this;
            aboutWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            ShowNavigationError(
                "About",
                ex);
        }
    }

    private async void ViewLowStockButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!CanManageOperations())
        {
            ShowAccessDenied();
            return;
        }

        try
        {
            var productWindow =
     ScopedWindow.Create<
         Products.ProductWindow>(
         App.AppHost.Services);

            productWindow.ShowLowStockOnlyOnLoad =
                true;

            productWindow.Owner =
                this;

            productWindow.ShowDialog();

            await LoadDashboardAsync();
        }
        catch (Exception ex)
        {
            ShowNavigationError(
                "Low Stock Products",
                ex);
        }
    }

    private static void ShowNavigationError(
        string moduleName,
        Exception exception)
    {
        MessageBox.Show(
            $"{moduleName} could not be opened.\n\n" +
            $"{exception.Message}",
            $"{moduleName} Error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    #endregion

    #region Dashboard

    private void LoadWelcomeMessage()
    {
        if (_userSession.CurrentUser == null)
            return;

        int hour =
            DateTime.Now.Hour;

        string greeting;

        if (hour < 12)
        {
            greeting = "Good Morning";
        }
        else if (hour < 17)
        {
            greeting = "Good Afternoon";
        }
        else
        {
            greeting = "Good Evening";
        }

        WelcomeTextBlock.Text =
            $"{greeting}, " +
            $"{_userSession.CurrentUser.FullName} 👋";
    }

    private void ApplyRolePermissions()
    {
        if (_userSession.IsAdministrator)
            return;

        if (_userSession.IsManager)
        {
            SidebarUsersButton.Visibility =
                Visibility.Collapsed;

            SidebarSettingsButton.Visibility =
                Visibility.Collapsed;

            return;
        }

        if (_userSession.IsCashier)
        {
            SidebarProductsButton.Visibility =
                Visibility.Collapsed;

            SidebarCategoriesButton.Visibility =
                Visibility.Collapsed;

            SidebarInventoryButton.Visibility =
                Visibility.Collapsed;

            SidebarUsersButton.Visibility =
                Visibility.Collapsed;

            SidebarSettingsButton.Visibility =
                Visibility.Collapsed;

            SidebarSuppliersButton.Visibility =
                Visibility.Collapsed;

            SidebarReportsButton.Visibility =
                Visibility.Collapsed;

            QuickProductsButton.Visibility =
                Visibility.Collapsed;

            QuickCategoriesButton.Visibility =
                Visibility.Collapsed;

            QuickInventoryButton.Visibility =
                Visibility.Collapsed;

            QuickReportsButton.Visibility =
                Visibility.Collapsed;

            ViewLowStockButton.Visibility =
                Visibility.Collapsed;
        }
    }

    private void LogoutButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        var result =
            MessageBox.Show(
                "Are you sure you want to logout?",
                "Logout",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        _clockTimer.Stop();

        _userSession.CurrentUser =
            null;

        var loginWindow =
            ScopedWindow.Create<LoginWindow>(
                App.AppHost.Services);

        System.Windows.Application.Current.MainWindow =
     loginWindow;

        loginWindow.Show();

        Close();
    }

    #endregion

    #region Charts

    private async Task LoadChartsAsync()
    {
        await LoadSalesTrendChartAsync();
        await LoadPaymentPieChartAsync();
        await LoadTopProductsChartAsync();
    }

    private async Task LoadSalesTrendChartAsync()
    {
        var data =
            await _dashboardService
                .GetLast7DaysSalesAsync();

        SalesTrendChart.Series =
            new ISeries[]
            {
                new LineSeries<decimal>
                {
                    Name = "Sales",

                    Values = data
                        .Select(item =>
                            item.TotalSales)
                        .ToArray(),

                    GeometrySize = 8,
                    LineSmoothness = 0.6,
                    Fill = null
                }
            };

        SalesTrendChart.XAxes =
            new[]
            {
                new Axis
                {
                    Labels = data
                        .Select(item =>
                            item.Day)
                        .ToArray()
                }
            };

        SalesTrendChart.YAxes =
            new[]
            {
                new Axis
                {
                    Labeler = value =>
                        $"GH₵{value:N0}"
                }
            };
    }

    private async Task LoadPaymentPieChartAsync()
    {
        var data =
            await _dashboardService
                .GetPaymentBreakdownAsync();

        PaymentPieChart.Series = data
            .Select(item =>
                (ISeries)new PieSeries<decimal>
                {
                    Name =
                        item.PaymentMethod,

                    Values =
                        new[] { item.Total },

                    DataLabelsPosition =
                        LiveChartsCore.Measure
                            .PolarLabelsPosition.Middle,

                    DataLabelsFormatter = point =>
                        $"GH₵{point.Coordinate.PrimaryValue:N2}"
                })
            .ToArray();
    }

    private async Task LoadTopProductsChartAsync()
    {
        var data =
            await _dashboardService
                .GetTopSellingProductsAsync();

        TopProductsChart.Series =
            new ISeries[]
            {
                new ColumnSeries<int>
                {
                    Name = "Quantity Sold",

                    Values = data
                        .Select(item =>
                            item.QuantitySold)
                        .ToArray()
                }
            };

        TopProductsChart.XAxes =
            new[]
            {
                new Axis
                {
                    Labels = data
                        .Select(item =>
                            item.ProductName)
                        .ToArray(),

                    LabelsRotation = 15
                }
            };

        TopProductsChart.YAxes =
            new[]
            {
                new Axis
                {
                    MinLimit = 0,
                    MinStep = 1
                }
            };
    }

    #endregion
}