namespace IPMAN.Application.Services;

public interface IDashboardService
{
    Task<int> GetCategoryCountAsync();

    Task<decimal> GetTodaySalesAsync();

    Task<int> GetTodayTransactionCountAsync();

    Task<int> GetTodayItemsSoldAsync();

    Task<string> GetBestSellingProductAsync();

    Task<List<string>> GetLowStockProductsAsync();
}