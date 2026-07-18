using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using IPMAN.Application.Models;

namespace IPMAN.Infrastructure.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Sale>> GetDailySalesAsync(
    DateTime date)
    {
        DateTime start = date.Date;
        DateTime end = start.AddDays(1);

        return await _context.Sales
            .AsNoTracking()
            .Where(sale =>
                sale.SaleDate >= start &&
                sale.SaleDate < end)
            .OrderByDescending(sale =>
                sale.SaleDate)
            .ToListAsync();
    }

    public async Task<List<Sale>> GetSalesByDateRangeAsync(
    DateTime fromDate,
    DateTime toDate)
    {
        DateTime start = fromDate.Date;
        DateTime end = toDate.Date.AddDays(1);

        if (fromDate.Date > toDate.Date)
        {
            throw new ArgumentException(
                "The From Date cannot be later than the To Date.");
        }

        return await _context.Sales
            .AsNoTracking()
            .Where(sale =>
                sale.SaleDate >= start &&
                sale.SaleDate < end)
            .OrderByDescending(sale =>
                sale.SaleDate)
            .ToListAsync();
    }
    public async Task<ProfitReportModel> GetProfitReportAsync(
    DateTime fromDate,
    DateTime toDate)
    {
        DateTime start = fromDate.Date;
        DateTime end = toDate.Date.AddDays(1);

        if (start >= end)
        {
            throw new ArgumentException(
                "The From Date cannot be later than the To Date.");
        }

        var saleItems = await _context.SaleItems
    .AsNoTracking()
            .Where(item =>
                item.Sale != null &&
                item.Sale.SaleDate >= start &&
                item.Sale.SaleDate < end)
            .Select(item => new
            {
                item.SaleId,
                item.Quantity,
                item.UnitCost,
                item.LineTotal
            })
            .ToListAsync();

        decimal revenue =
            saleItems.Sum(item => item.LineTotal);

        decimal costOfGoodsSold =
            saleItems.Sum(item =>
                item.UnitCost * item.Quantity);

        decimal grossProfit =
            revenue - costOfGoodsSold;

        decimal profitMargin =
            revenue == 0
                ? 0
                : grossProfit / revenue * 100;

        int totalTransactions =
            saleItems
                .Select(item => item.SaleId)
                .Distinct()
                .Count();

        int totalItemsSold =
            saleItems.Sum(item => item.Quantity);

        return new ProfitReportModel
        {
            Revenue = revenue,
            CostOfGoodsSold = costOfGoodsSold,
            GrossProfit = grossProfit,
            ProfitMargin = profitMargin,
            TotalTransactions = totalTransactions,
            TotalItemsSold = totalItemsSold
        };
    }
    public async Task<InventoryValuationSummaryModel>
    GetInventoryValuationAsync()
    {
        var items = await _context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Where(product => product.IsActive)
            .OrderBy(product => product.Name)
            .Select(product =>
                new InventoryValuationItemModel
                {
                    ProductId =
                        product.Id,

                    Barcode =
                        product.Barcode,

                    ProductName =
                        product.Name,

                    CategoryName =
                        product.Category.Name,

                    QuantityInStock =
                        product.QuantityInStock,

                    ReorderLevel =
                        product.ReorderLevel,

                    UnitCost =
                        product.CostPrice,

                    SellingPrice =
                        product.SellingPrice
                })
            .ToListAsync();

        return new InventoryValuationSummaryModel
        {
            Items = items,

            TotalProducts =
                items.Count,

            TotalUnits =
                items.Sum(item =>
                    item.QuantityInStock),

            LowStockProducts =
                items.Count(item =>
                    item.QuantityInStock > 0 &&
                    item.QuantityInStock <=
                        item.ReorderLevel),

            OutOfStockProducts =
                items.Count(item =>
                    item.QuantityInStock <= 0),

            TotalCostValue =
                items.Sum(item =>
                    item.CostValue),

            TotalRetailValue =
                items.Sum(item =>
                    item.RetailValue),

            PotentialProfit =
                items.Sum(item =>
                    item.PotentialProfit)
        };
    }
}