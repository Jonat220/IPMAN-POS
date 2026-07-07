using IPMAN.Application.Services;
using IPMAN.Infrastructure.Services;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Windows;

namespace IPMAN.POS.UI;

public partial class App : System.Windows.Application
{
    public static IHost AppHost { get; private set; } = null!;

    public App()
    {
        AppHost = Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration((context, config) =>
            {
                config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            })
            .ConfigureServices((context, services) =>
            {
                string connectionString = context.Configuration.GetConnectionString("DefaultConnection")
                    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

                services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseSqlServer(connectionString));

                services.AddScoped<IAuthenticationService, AuthenticationService>();

                services.AddScoped<ICategoryService, CategoryService>();
                services.AddScoped<IProductService, ProductService>();

                services.AddScoped<IDashboardService, DashboardService>();

                services.AddScoped<IInventoryService, InventoryService>();

                services.AddTransient<Views.LoginWindow>();
                services.AddTransient<Views.Dashboard.DashboardWindow>();

                services.AddTransient<Views.Categories.CategoryWindow>();
                services.AddTransient<Views.Products.ProductWindow>();

                services.AddTransient<Views.Products.ProductWindow>();

                services.AddTransient<Views.Inventory.InventoryWindow>();

                services.AddTransient<Views.POS.POSWindow>();

                services.AddScoped<ISaleService, SaleService>();

                services.AddTransient<Views.Sales.SalesHistoryWindow>();

                services.AddTransient<Views.Sales.SaleDetailsWindow>();

                services.AddTransient<Views.Receipts.ReceiptWindow>();

                services.AddTransient<Views.Reports.ReportsWindow>();

                services.AddScoped<IReportService, ReportService>();

                services.AddScoped<IUserService, UserService>();

                services.AddTransient<Views.Users.UserManagementWindow>();

                services.AddTransient<Views.Users.AddUserWindow>();

                services.AddSingleton<UserSession>();
            })
            .Build();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        await AppHost.StartAsync();

        using (var scope = AppHost.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await IPMAN.Infrastructure.Data.Seed.DatabaseSeeder.SeedAsync(dbContext);
        }

        var loginWindow = AppHost.Services.GetRequiredService<Views.LoginWindow>();
        loginWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await AppHost.StopAsync();
        AppHost.Dispose();

        base.OnExit(e);
    }
}