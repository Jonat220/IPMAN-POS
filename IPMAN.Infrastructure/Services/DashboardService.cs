using IPMAN.Application.Services;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using IPMAN.Application.Models;

namespace IPMAN.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _context;

    public DashboardService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int> GetCategoryCountAsync()
    {
        return await _context.Categories.CountAsync(c => c.IsActive);
    }

    public async Task<decimal> GetTodaySalesAsync()
    {
        DateTime today = DateTime.Today;
        DateTime tomorrow = today.AddDays(1);

        return await _context.Sales
            .Where(s => s.SaleDate >= today && s.SaleDate < tomorrow)
            .SumAsync(s => s.TotalAmount);
    }

    public async Task<int> GetTodayTransactionCountAsync()
    {
        DateTime today = DateTime.Today;
        DateTime tomorrow = today.AddDays(1);

        return await _context.Sales
            .CountAsync(s => s.SaleDate >= today && s.SaleDate < tomorrow);
    }

    public async Task<int> GetTodayItemsSoldAsync()
    {
        DateTime today = DateTime.Today;
        DateTime tomorrow = today.AddDays(1);

        return await _context.SaleItems
            .Where(i => i.Sale != null &&
                        i.Sale.SaleDate >= today &&
                        i.Sale.SaleDate < tomorrow)
            .SumAsync(i => i.Quantity);
    }
    public async Task<string> GetBestSellingProductAsync()
    {
        var bestSeller = await _context.SaleItems
            .Include(s => s.Product)
            .GroupBy(s => s.Product!.Name)
            .Select(g => new
            {
                ProductName = g.Key,
                QuantitySold = g.Sum(x => x.Quantity)
            })
            .OrderByDescending(x => x.QuantitySold)
            .FirstOrDefaultAsync();

        return bestSeller == null
            ? "No sales yet"
            : $"{bestSeller.ProductName} ({bestSeller.QuantitySold} sold)";
    }
    public async Task<List<string>> GetLowStockProductsAsync()
    {
        return await _context.Products
            .Where(p => p.IsActive && p.QuantityInStock <= p.ReorderLevel)
            .OrderBy(p => p.QuantityInStock)
            .Select(p => $"{p.Name} - {p.QuantityInStock} left")
            .Take(5)
            .ToListAsync();
    }
    public async Task<int> GetProductCountAsync()
    {
        return await _context.Products
            .CountAsync(product => product.IsActive);
    }

    public async Task<int> GetLowStockCountAsync()
    {
        return await _context.Products
            .CountAsync(product =>
                product.IsActive &&
                product.QuantityInStock <= product.ReorderLevel);
    }
    public async Task<List<DailySalesChartItem>> GetLast7DaysSalesAsync()
    {
        DateTime today = DateTime.Today;
        DateTime startDate = today.AddDays(-6);
        DateTime endDate = today.AddDays(1);

        var salesByDate = await _context.Sales
            .Where(sale =>
                sale.SaleDate >= startDate &&
                sale.SaleDate < endDate)
            .GroupBy(sale => sale.SaleDate.Date)
            .Select(group => new
            {
                Date = group.Key,
                TotalSales = group.Sum(sale => sale.TotalAmount)
            })
            .ToListAsync();

        var result = new List<DailySalesChartItem>();

        for (int dayOffset = 0; dayOffset < 7; dayOffset++)
        {
            DateTime date = startDate.AddDays(dayOffset);

            decimal total = salesByDate
                .Where(item => item.Date == date)
                .Select(item => item.TotalSales)
                .FirstOrDefault();

            result.Add(new DailySalesChartItem
            {
                Day = date.ToString("ddd"),
                TotalSales = total
            });
        }

        return result;
    }
    public async Task<List<PaymentChartItem>> GetPaymentBreakdownAsync()
    {
        DateTime today = DateTime.Today;
        DateTime tomorrow = today.AddDays(1);

        return await _context.Sales
            .Where(sale =>
                sale.SaleDate >= today &&
                sale.SaleDate < tomorrow)
            .GroupBy(sale =>
                string.IsNullOrWhiteSpace(sale.PaymentMethod)
                    ? "Cash"
                    : sale.PaymentMethod)
            .Select(group => new PaymentChartItem
            {
                PaymentMethod = group.Key,
                Total = group.Sum(sale => sale.TotalAmount)
            })
            .OrderByDescending(item => item.Total)
            .ToListAsync();
    }
    public async Task<List<ProductSalesChartItem>> GetTopSellingProductsAsync()
    {
        DateTime today = DateTime.Today;
        DateTime tomorrow = today.AddDays(1);

        return await _context.SaleItems
            .Where(item =>
                item.Sale != null &&
                item.Sale.SaleDate >= today &&
                item.Sale.SaleDate < tomorrow)
            .GroupBy(item => item.Product!.Name)
            .Select(group => new ProductSalesChartItem
            {
                ProductName = group.Key,
                QuantitySold = group.Sum(item => item.Quantity)
            })
            .OrderByDescending(item => item.QuantitySold)
            .Take(5)
            .ToListAsync();
    }
}