using IPMAN.Application.Services;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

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
}