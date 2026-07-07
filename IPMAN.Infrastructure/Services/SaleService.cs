using IPMAN.Application.Models;
using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IPMAN.Infrastructure.Services;

public class SaleService : ISaleService
{
    private readonly ApplicationDbContext _context;

    public SaleService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Sale?> CompleteSaleAsync(SaleRequest request)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var sale = new Sale
            {
                SaleNumber = $"INV-{DateTime.Now:yyyyMMddHHmmss}",
                SaleDate = DateTime.Now,
                CashReceived = request.CashReceived
            };

            decimal totalAmount = 0;

            foreach (var requestItem in request.Items)
            {
                var product = await _context.Products.FindAsync(requestItem.ProductId);

                if (product == null)
                    throw new Exception("Product not found.");

                if (product.QuantityInStock < requestItem.Quantity)
                    throw new Exception($"Not enough stock for {product.Name}.");

                var lineTotal = product.SellingPrice * requestItem.Quantity;

                sale.SaleItems.Add(new SaleItem
                {
                    ProductId = product.Id,
                    Quantity = requestItem.Quantity,
                    UnitPrice = product.SellingPrice,
                    LineTotal = lineTotal
                });

                product.QuantityInStock -= requestItem.Quantity;
                totalAmount += lineTotal;
            }

            sale.TotalAmount = totalAmount;
            sale.ChangeGiven = request.CashReceived - totalAmount;

            _context.Sales.Add(sale);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return sale;
        }
        catch
        {
            await transaction.RollbackAsync();
            return null;
        }
    }
    public async Task<List<Sale>> GetAllSalesAsync()
    {
        return await _context.Sales
            .OrderByDescending(s => s.SaleDate)
            .ToListAsync();
    }
    public async Task<List<SaleItem>> GetSaleItemsAsync(int saleId)
    {
        return await _context.SaleItems
            .Where(s => s.SaleId == saleId)
            .Include(s => s.Product)
            .ToListAsync();
    }
}