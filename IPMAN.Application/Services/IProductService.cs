using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public interface IProductService
{
    Task<List<Product>> GetAllAsync();

    Task<Product?> GetByBarcodeAsync(string barcode);
    Task<List<Product>> SearchAsync(string searchText);

    Task<bool> BarcodeExistsAsync(string barcode, int? excludeProductId = null);

    Task AddAsync(Product product);

    Task UpdateAsync(Product product);

    Task DeleteAsync(Product product);

    Task<Product?> GetByIdAsync(int productId);

    Task<List<Product>> GetLowStockProductsAsync();

    Task<int> GetTotalProductsCountAsync();

    Task<int> GetOutOfStockCountAsync();
}