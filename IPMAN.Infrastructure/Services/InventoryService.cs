using IPMAN.Application.Common;
using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IPMAN.Infrastructure.Services;

public class InventoryService : IInventoryService
{
    private readonly ApplicationDbContext _context;

    public InventoryService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task SaveMovementAsync(
        int productId,
        string movementType,
        int quantity,
        string reason)
    {
        var product = await _context.Products.FindAsync(productId);

        if (product == null)
            throw new Exception("Product not found.");

        switch (movementType)
        {
            case StockMovementTypes.StockIn:
            case StockMovementTypes.CustomerReturn:
                product.QuantityInStock += quantity;
                break;

            case StockMovementTypes.StockOut:

                if (product.QuantityInStock < quantity)
                {
                    throw new Exception(
                        $"Insufficient stock.\n\nAvailable: {product.QuantityInStock}");
                }

                product.QuantityInStock -= quantity;
                break;

            case StockMovementTypes.Adjustment:
                product.QuantityInStock += quantity;
                break;

            default:
                throw new Exception("Invalid movement type.");
        }

        var movement = new StockMovement
        {
            ProductId = productId,
            MovementType = movementType,
            Quantity = quantity,
            Reason = reason,
            CreatedAt = DateTime.Now
        };

        _context.StockMovements.Add(movement);

        await _context.SaveChangesAsync();
    }

    public async Task<List<Product>> GetProductsAsync()
    {
        return await _context.Products
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<List<StockMovement>> GetStockHistoryAsync(int productId)
    {
        return await _context.StockMovements
            .Include(s => s.Product)
            .Where(s => s.ProductId == productId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<StockMovement>> GetAllStockHistoryAsync()
    {
        return await _context.StockMovements
            .Include(s => s.Product)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();
    }
}