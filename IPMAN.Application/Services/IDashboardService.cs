namespace IPMAN.Application.Services;
using IPMAN.Application.Models;

public interface IDashboardService
{
    Task<int> GetProductCountAsync();

    Task<int> GetLowStockCountAsync();

    Task<decimal> GetTodaySalesAsync();

    Task<int> GetTodayTransactionCountAsync();

    Task<int> GetTodayItemsSoldAsync();

    Task<string> GetBestSellingProductAsync();

    Task<List<string>> GetLowStockProductsAsync();

    Task<List<DailySalesChartItem>> GetLast7DaysSalesAsync();

    Task<List<PaymentChartItem>> GetPaymentBreakdownAsync();

    Task<List<ProductSalesChartItem>> GetTopSellingProductsAsync();
}