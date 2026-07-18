using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IPMAN.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly ApplicationDbContext _context;

    public ProductService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Product>> GetAllAsync()
    {
        return await _context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.Supplier)
            .Where(product => product.IsActive)
            .OrderBy(product => product.Name)
            .ToListAsync();
    }

    public async Task<List<Product>> SearchAsync(
        string searchText)
    {
        string term = searchText.Trim();

        if (string.IsNullOrWhiteSpace(term))
            return await GetAllAsync();

        return await _context.Products
     .AsNoTracking()
     .Include(product => product.Category)
     .Include(product => product.Supplier)
     .Where(product =>
         product.IsActive &&
         (
             product.Name.Contains(term) ||
             product.Barcode.Contains(term) ||
             product.Category.Name.Contains(term) ||
             (
                 product.Supplier != null &&
                 product.Supplier.Name.Contains(term)
             )
         ))
     .OrderBy(product => product.Name)
     .ToListAsync();
    }

    public async Task AddAsync(Product product)
    {
        ValidateProduct(product);

        product.Barcode = product.Barcode.Trim();
        product.Name = product.Name.Trim();

        bool barcodeExists = await _context.Products
            .AnyAsync(existingProduct =>
                existingProduct.IsActive &&
                existingProduct.Barcode == product.Barcode);

        if (barcodeExists)
        {
            throw new InvalidOperationException(
                "A product with this barcode already exists.");
        }

        bool categoryExists = await _context.Categories
            .AnyAsync(category =>
                category.Id == product.CategoryId &&
                category.IsActive);

        if (!categoryExists)
        {
            throw new InvalidOperationException(
                "The selected category does not exist or is inactive.");
        }

        product.IsActive = true;
        product.CreatedAt = DateTime.Now;

        await _context.Products.AddAsync(product);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Product product)
    {
        ValidateProduct(product);

        string barcode = product.Barcode.Trim();
        string productName = product.Name.Trim();

        var existingProduct = await _context.Products
            .FirstOrDefaultAsync(existing =>
                existing.Id == product.Id &&
                existing.IsActive);

        if (existingProduct == null)
        {
            throw new InvalidOperationException(
                "The selected product could not be found.");
        }

        bool barcodeExists = await _context.Products
            .AnyAsync(otherProduct =>
                otherProduct.IsActive &&
                otherProduct.Id != product.Id &&
                otherProduct.Barcode == barcode);

        if (barcodeExists)
        {
            throw new InvalidOperationException(
                "Another product already uses this barcode.");
        }

        bool categoryExists = await _context.Categories
            .AnyAsync(category =>
                category.Id == product.CategoryId &&
                category.IsActive);

        if (!categoryExists)
        {
            throw new InvalidOperationException(
                "The selected category does not exist or is inactive.");
        }

        existingProduct.Barcode = barcode;
        existingProduct.Name = productName;
        existingProduct.CategoryId = product.CategoryId;
        existingProduct.CostPrice = product.CostPrice;
        existingProduct.SellingPrice = product.SellingPrice;
        existingProduct.ReorderLevel = product.ReorderLevel;
        existingProduct.SupplierId = product.SupplierId;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Product product)
    {
        var existingProduct = await _context.Products
            .FirstOrDefaultAsync(existing =>
                existing.Id == product.Id &&
                existing.IsActive);

        if (existingProduct == null)
        {
            throw new InvalidOperationException(
                "The selected product could not be found.");
        }

        existingProduct.IsActive = false;

        await _context.SaveChangesAsync();
    }

    public async Task<bool> BarcodeExistsAsync(
        string barcode,
        int? excludeProductId = null)
    {
        string normalizedBarcode = barcode.Trim();

        if (string.IsNullOrWhiteSpace(normalizedBarcode))
            return false;

        return await _context.Products
            .AnyAsync(product =>
                product.IsActive &&
                product.Barcode == normalizedBarcode &&
                (!excludeProductId.HasValue ||
                 product.Id != excludeProductId.Value));
    }

    public async Task<Product?> GetByBarcodeAsync(
        string barcode)
    {
        string normalizedBarcode = barcode.Trim();

        if (string.IsNullOrWhiteSpace(normalizedBarcode))
            return null;

        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(product =>
                product.Barcode == normalizedBarcode &&
                product.IsActive);
    }

    public async Task<Product?> GetByIdAsync(
        int productId)
    {
        if (productId <= 0)
            return null;

        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(product =>
                product.Id == productId &&
                product.IsActive);
    }

    private static void ValidateProduct(Product product)
    {
        if (product == null)
        {
            throw new ArgumentNullException(
                nameof(product));
        }

        string barcode = product.Barcode?.Trim()
            ?? string.Empty;

        string productName = product.Name?.Trim()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(barcode))
        {
            throw new InvalidOperationException(
                "Barcode is required.");
        }

        if (barcode.Length < 4 ||
            barcode.Length > 50)
        {
            throw new InvalidOperationException(
                "Barcode must contain between 4 and 50 characters.");
        }

        if (string.IsNullOrWhiteSpace(productName))
        {
            throw new InvalidOperationException(
                "Product name is required.");
        }

        if (productName.Length < 2 ||
            productName.Length > 150)
        {
            throw new InvalidOperationException(
                "Product name must contain between 2 and 150 characters.");
        }

        if (product.CategoryId <= 0)
        {
            throw new InvalidOperationException(
                "Select a valid category.");
        }

        if (product.CostPrice < 0)
        {
            throw new InvalidOperationException(
                "Cost price cannot be negative.");
        }

        if (product.SellingPrice <= 0)
        {
            throw new InvalidOperationException(
                "Selling price must be greater than zero.");
        }

        if (product.QuantityInStock < 0)
        {
            throw new InvalidOperationException(
                "Stock quantity cannot be negative.");
        }

        if (product.QuantityInStock > 10_000_000)
        {
            throw new InvalidOperationException(
                "Stock quantity is unreasonably high.");
        }

        if (product.ReorderLevel < 0)
        {
            throw new InvalidOperationException(
                "Reorder level cannot be negative.");
        }

        if (product.ReorderLevel > 1_000_000)
        {
            throw new InvalidOperationException(
                "Reorder level is unreasonably high.");
        }

        // Selling below cost is intentionally not blocked here.
        // ProductWindow warns the user and requires confirmation.
    }
    public async Task<List<Product>>
    GetLowStockProductsAsync()
    {
        return await _context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.Supplier)
            .Where(product =>
                product.IsActive &&
                product.QuantityInStock <=
                    product.ReorderLevel)
            .OrderBy(product =>
                product.QuantityInStock)
            .ThenBy(product =>
                product.Name)
            .ToListAsync();
    }
    public async Task<int> GetTotalProductsCountAsync()
    {
        return await _context.Products
            .CountAsync(p => p.IsActive);
    }

    public async Task<int> GetOutOfStockCountAsync()
    {
        return await _context.Products
            .CountAsync(p =>
                p.IsActive &&
                p.QuantityInStock == 0);
    }
}