using IPMAN.Application.Services;
using IPMAN.Infrastructure.Data;
using IPMAN.Infrastructure.Services;
using IPMAN.POS.UI.Utilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace IPMAN.POS.UI;

public partial class App : System.Windows.Application
{
    public static IHost AppHost { get; private set; } = null!;

    private bool _isShuttingDown;

    public App()
    {
        DispatcherUnhandledException +=
            App_DispatcherUnhandledException;

        AppDomain.CurrentDomain.UnhandledException +=
            CurrentDomain_UnhandledException;

        TaskScheduler.UnobservedTaskException +=
            TaskScheduler_UnobservedTaskException;

        AppHost = Host.CreateDefaultBuilder()
           .ConfigureAppConfiguration((context, configuration) =>
           {
               configuration.SetBasePath(AppContext.BaseDirectory);

               configuration.AddJsonFile(
                   "appsettings.json",
                   optional: false,
                   reloadOnChange: false);
           })
            .ConfigureServices((context, services) =>
            {
                string connectionString =
                    context.Configuration
                        .GetConnectionString("DefaultConnection")
                    ?? throw new InvalidOperationException(
                        "Connection string 'DefaultConnection' was not found.");

                services.AddDbContext<ApplicationDbContext>(
                    options =>
                        options.UseSqlServer(
                            connectionString,
                            sqlOptions =>
                            {
                                sqlOptions.EnableRetryOnFailure(
                                    maxRetryCount: 3,
                                    maxRetryDelay:
                                        TimeSpan.FromSeconds(5),
                                    errorNumbersToAdd: null);
                            }));

                // Application services
                services.AddScoped<
                    IAuthenticationService,
                    AuthenticationService>();

                services.AddScoped<
                    ICategoryService,
                    CategoryService>();

                services.AddScoped<
                    IProductService,
                    ProductService>();

                services.AddScoped<
                    IDashboardService,
                    DashboardService>();

                services.AddScoped<
                    IInventoryService,
                    InventoryService>();

                services.AddScoped<
                    ISaleService,
                    SaleService>();

                services.AddScoped<
                    IReportService,
                    ReportService>();

                services.AddScoped<
                    ICompanyService,
                    CompanyService>();

                services.AddScoped<
                    IUserService,
                    UserService>();

                services.AddScoped<
                    ISupplierService,
                    SupplierService>();

                services.AddScoped<
                    IBackupService,
                    BackupService>();

                services.AddScoped<
                    IRestoreService,
                    RestoreService>();

                // Current authenticated user
                services.AddSingleton<UserSession>();

                // Windows
                services.AddTransient<Views.LoginWindow>();

                services.AddTransient<
                    Views.Dashboard.DashboardWindow>();

                services.AddTransient<
                    Views.Categories.CategoryWindow>();

                services.AddTransient<
                    Views.Products.ProductWindow>();

                services.AddTransient<
                    Views.Inventory.InventoryWindow>();

                services.AddTransient<
                    Views.Suppliers.SupplierWindow>();

                services.AddTransient<
                    Views.POS.POSWindow>();

                services.AddTransient<
                    Views.Sales.SalesHistoryWindow>();

                services.AddTransient<
                    Views.Reports.ReportsWindow>();

                services.AddTransient<
                    Views.Users.UserManagementWindow>();

                services.AddTransient<
                    Views.Users.AddUserWindow>();

                services.AddTransient<
                    Views.Settings.CompanySettingsWindow>();

                services.AddTransient<
                    Views.About.AboutWindow>();
            })
            .Build();
    }

    protected override async void OnStartup(
        StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            await AppHost.StartAsync();

            await InitializeDatabaseAsync();

            var loginWindow =
    ScopedWindow.Create<Views.LoginWindow>(
        AppHost.Services);

            MainWindow = loginWindow;

            loginWindow.Show();
        }
        catch (Exception ex)
        {
            ErrorLogger.Log(
                ex,
                "Application startup");

            MessageBox.Show(
                BuildStartupErrorMessage(ex),
                "ShopMaster Startup Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(-1);
        }
    }

    private static async Task InitializeDatabaseAsync()
    {
        using var scope =
            AppHost.Services.CreateScope();

        var dbContext =
            scope.ServiceProvider
                .GetRequiredService<
                    ApplicationDbContext>();

        // Creates a new database when required and applies
        // every pending EF Core migration.
        await dbContext.Database.MigrateAsync();

        // Adds required roles, users, or other initial data.
        await IPMAN.Infrastructure.Data.Seed
     .DatabaseSeeder
     .SeedAsync(dbContext);
    }

    private static string BuildStartupErrorMessage(
        Exception exception)
    {
        Exception rootException =
            GetRootException(exception);

        if (rootException
            is Microsoft.Data.SqlClient.SqlException)
        {
            return
                "ShopMaster could not connect to SQL Server.\n\n" +
                "Please confirm that:\n" +
                "• SQL Server is installed and running.\n" +
                "• The configured server name is correct.\n" +
                "• Your Windows account has database access.\n\n" +
                "Technical details were saved in the Logs folder.";
        }

        if (rootException is FileNotFoundException)
        {
            return
                "A required ShopMaster configuration file " +
                "could not be found.\n\n" +
                "Please reinstall or repair the application.\n\n" +
                "Technical details were saved in the Logs folder.";
        }

        return
            "ShopMaster could not start correctly.\n\n" +
            "Please check the database service and try again.\n\n" +
            "Technical details were saved in the Logs folder.";
    }

    private static Exception GetRootException(
        Exception exception)
    {
        Exception current =
            exception;

        while (current.InnerException != null)
        {
            current =
                current.InnerException;
        }

        return current;
    }

    private void App_DispatcherUnhandledException(
    object sender,
    DispatcherUnhandledExceptionEventArgs e)
    {
        ErrorLogger.Log(
            e.Exception,
            "WPF dispatcher exception");

        MessageBox.Show(
            "ShopMaster encountered an unexpected error.\n\n" +
            "The error was recorded in the Logs folder. " +
            "The application will now close.",
            "Unexpected Error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;

        Shutdown(-1);
    }

    private static void CurrentDomain_UnhandledException(
        object sender,
        UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject
            is Exception exception)
        {
            ErrorLogger.Log(
                exception,
                "Fatal application-domain exception");
        }
    }

    private static void TaskScheduler_UnobservedTaskException(
        object? sender,
        UnobservedTaskExceptionEventArgs e)
    {
        ErrorLogger.Log(
            e.Exception,
            "Unobserved background task exception");

        e.SetObserved();
    }

    protected override async void OnExit(
        ExitEventArgs e)
    {
        if (!_isShuttingDown)
        {
            _isShuttingDown = true;

            try
            {
                await AppHost.StopAsync(
                    TimeSpan.FromSeconds(5));
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(
                    ex,
                    "Application shutdown");
            }
            finally
            {
                AppHost.Dispose();
            }
        }

        base.OnExit(e);
    }
}