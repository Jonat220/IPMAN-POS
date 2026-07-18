using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public interface IInventoryService
{
    Task SaveMovementAsync(
    int productId,
    string movementType,
    int quantity,
    string reason,
    int? userId);

    Task<List<Product>> GetProductsAsync();

    Task<List<StockMovement>> GetStockHistoryAsync(int productId);

    Task<List<StockMovement>> GetAllStockHistoryAsync();
}