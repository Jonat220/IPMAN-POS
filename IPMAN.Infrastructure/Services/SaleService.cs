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

    public async Task CompleteSaleAsync(
        Sale sale,
        List<SaleItem> saleItems)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            // Save Sale
            _context.Sales.Add(sale);
            await _context.SaveChangesAsync();

            foreach (var item in saleItems)
            {
                item.SaleId = sale.Id;

                _context.SaleItems.Add(item);

                var product = await _context.Products.FindAsync(item.ProductId);

                if (product == null)
                    throw new Exception("Product not found.");

                product.QuantityInStock -= item.Quantity;
            }

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}