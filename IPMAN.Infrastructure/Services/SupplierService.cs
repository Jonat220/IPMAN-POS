using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IPMAN.Infrastructure.Services;

public class SupplierService : ISupplierService
{
    private readonly ApplicationDbContext _context;

    public SupplierService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Supplier>> GetAllAsync()
    {
        return await _context.Suppliers
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync();
    }

    public async Task<List<Supplier>> SearchAsync(string searchText)
    {
        return await _context.Suppliers
            .Where(s => s.IsActive &&
                (s.Name.Contains(searchText) ||
                 s.ContactPerson.Contains(searchText) ||
                 s.PhoneNumber.Contains(searchText)))
            .OrderBy(s => s.Name)
            .ToListAsync();
    }

    public async Task AddAsync(Supplier supplier)
    {
        await _context.Suppliers.AddAsync(supplier);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Supplier supplier)
    {
        _context.Suppliers.Update(supplier);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Supplier supplier)
    {
        supplier.IsActive = false;
        await _context.SaveChangesAsync();
    }

    public async Task<bool> SupplierExistsAsync(string supplierName)
    {
        return await _context.Suppliers
            .AnyAsync(s =>
                s.Name == supplierName &&
                s.IsActive);
    }
}