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
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }
    public async Task<List<Product>> SearchAsync(string searchText)
    {
        return await _context.Products
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Where(p => p.IsActive &&
                   (p.Name.Contains(searchText) ||
                    p.Barcode.Contains(searchText)))
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task AddAsync(Product product)
    {
        await _context.Products.AddAsync(product);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Product product)
    {
        _context.Products.Update(product);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Product product)
    {
        product.IsActive = false;

        await _context.SaveChangesAsync();
    }
    public async Task<bool> BarcodeExistsAsync(string barcode, int? excludeProductId = null)
    {
        return await _context.Products
            .AnyAsync(p =>
                p.Barcode == barcode &&
                p.IsActive &&
                (!excludeProductId.HasValue || p.Id != excludeProductId.Value));
    }
    public async Task<Product?> GetByBarcodeAsync(string barcode)
    {
        return await _context.Products
            .FirstOrDefaultAsync(p =>
                p.Barcode == barcode &&
                p.IsActive);
    }
}