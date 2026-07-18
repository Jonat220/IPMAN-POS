using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IPMAN.Infrastructure.Services;

public class SupplierService : ISupplierService
{
    private readonly ApplicationDbContext _context;

    public SupplierService(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Supplier>>
        GetAllAsync()
    {
        return await _context.Suppliers
            .AsNoTracking()
            .Where(supplier =>
                supplier.IsActive)
            .OrderBy(supplier =>
                supplier.Name)
            .ToListAsync();
    }

    public async Task<List<Supplier>>
        SearchAsync(
            string searchText)
    {
        string term =
            searchText?.Trim()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(term))
        {
            return await GetAllAsync();
        }

        return await _context.Suppliers
            .AsNoTracking()
            .Where(supplier =>
                supplier.IsActive &&
                (
                    supplier.Name.Contains(term) ||
                    supplier.ContactPerson.Contains(term) ||
                    supplier.PhoneNumber.Contains(term) ||
                    supplier.Email.Contains(term) ||
                    supplier.Address.Contains(term)
                ))
            .OrderBy(supplier =>
                supplier.Name)
            .ToListAsync();
    }

    public async Task AddAsync(
        Supplier supplier)
    {
        ValidateSupplier(supplier);

        NormalizeSupplier(supplier);

        bool activeDuplicateExists =
            await _context.Suppliers
                .AnyAsync(existing =>
                    existing.IsActive &&
                    existing.Name.Trim().ToUpper() ==
                        supplier.Name.ToUpper());

        if (activeDuplicateExists)
        {
            throw new InvalidOperationException(
                "A supplier with this name already exists.");
        }

        var inactiveSupplier =
            await _context.Suppliers
                .FirstOrDefaultAsync(existing =>
                    !existing.IsActive &&
                    existing.Name.Trim().ToUpper() ==
                        supplier.Name.ToUpper());

        if (inactiveSupplier != null)
        {
            inactiveSupplier.Name =
                supplier.Name;

            inactiveSupplier.ContactPerson =
                supplier.ContactPerson;

            inactiveSupplier.PhoneNumber =
                supplier.PhoneNumber;

            inactiveSupplier.Email =
                supplier.Email;

            inactiveSupplier.Address =
                supplier.Address;

            inactiveSupplier.IsActive =
                true;

            await _context.SaveChangesAsync();
            return;
        }

        supplier.IsActive =
            true;

        supplier.CreatedAt =
            DateTime.Now;

        await _context.Suppliers
            .AddAsync(supplier);

        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(
        Supplier supplier)
    {
        ArgumentNullException.ThrowIfNull(
            supplier);

        if (supplier.Id <= 0)
        {
            throw new InvalidOperationException(
                "Select a valid supplier.");
        }

        ValidateSupplier(supplier);

        NormalizeSupplier(supplier);

        var existingSupplier =
            await _context.Suppliers
                .FirstOrDefaultAsync(existing =>
                    existing.Id == supplier.Id &&
                    existing.IsActive);

        if (existingSupplier == null)
        {
            throw new InvalidOperationException(
                "The selected supplier could not be found.");
        }

        string comparisonName =
            supplier.Name.ToUpper();

        bool duplicateExists =
            await _context.Suppliers
                .AsNoTracking()
                .AnyAsync(otherSupplier =>
                    otherSupplier.IsActive &&
                    otherSupplier.Id != supplier.Id &&
                    otherSupplier.Name.Trim().ToUpper() ==
                        comparisonName);

        if (duplicateExists)
        {
            throw new InvalidOperationException(
                $"Another supplier already uses the name " +
                $"'{supplier.Name}'.");
        }

        existingSupplier.Name =
            supplier.Name;

        existingSupplier.ContactPerson =
            supplier.ContactPerson;

        existingSupplier.PhoneNumber =
            supplier.PhoneNumber;

        existingSupplier.Email =
            supplier.Email;

        existingSupplier.Address =
            supplier.Address;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(
        Supplier supplier)
    {
        ArgumentNullException.ThrowIfNull(
            supplier);

        var existingSupplier =
            await _context.Suppliers
                .FirstOrDefaultAsync(existing =>
                    existing.Id == supplier.Id &&
                    existing.IsActive);

        if (existingSupplier == null)
        {
            throw new InvalidOperationException(
                "The selected supplier could not be found.");
        }

        bool hasActiveProducts =
            await _context.Products
                .AnyAsync(product =>
                    product.IsActive &&
                    product.SupplierId ==
                        existingSupplier.Id);

        if (hasActiveProducts)
        {
            throw new InvalidOperationException(
                "This supplier cannot be deactivated because " +
                "it is assigned to one or more active products.\n\n" +
                "Remove or change the supplier on those products first.");
        }

        existingSupplier.IsActive =
            false;

        await _context.SaveChangesAsync();
    }

    public async Task<bool> SupplierExistsAsync(
        string supplierName,
        int? excludeSupplierId = null)
    {
        string normalizedName =
            supplierName?.Trim()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(
                normalizedName))
        {
            return false;
        }

        string comparisonName =
            normalizedName.ToUpper();

        return await _context.Suppliers
            .AsNoTracking()
            .AnyAsync(supplier =>
                supplier.IsActive &&
                supplier.Name.Trim().ToUpper() ==
                    comparisonName &&
                (!excludeSupplierId.HasValue ||
                 supplier.Id !=
                    excludeSupplierId.Value));
    }

    private static void ValidateSupplier(
        Supplier supplier)
    {
        ArgumentNullException.ThrowIfNull(
            supplier);

        string name =
            supplier.Name?.Trim()
            ?? string.Empty;

        string contactPerson =
            supplier.ContactPerson?.Trim()
            ?? string.Empty;

        string phoneNumber =
            supplier.PhoneNumber?.Trim()
            ?? string.Empty;

        string email =
            supplier.Email?.Trim()
            ?? string.Empty;

        string address =
            supplier.Address?.Trim()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException(
                "Supplier name is required.");
        }

        if (name.Length < 2 ||
            name.Length > 150)
        {
            throw new InvalidOperationException(
                "Supplier name must contain between " +
                "2 and 150 characters.");
        }

        if (contactPerson.Length > 150)
        {
            throw new InvalidOperationException(
                "Contact person cannot exceed 150 characters.");
        }

        if (phoneNumber.Length > 30)
        {
            throw new InvalidOperationException(
                "Phone number cannot exceed 30 characters.");
        }

        if (email.Length > 200)
        {
            throw new InvalidOperationException(
                "Email cannot exceed 200 characters.");
        }

        if (address.Length > 300)
        {
            throw new InvalidOperationException(
                "Address cannot exceed 300 characters.");
        }
    }

    private static void NormalizeSupplier(
        Supplier supplier)
    {
        supplier.Name =
            supplier.Name.Trim();

        supplier.ContactPerson =
            supplier.ContactPerson?.Trim()
            ?? string.Empty;

        supplier.PhoneNumber =
            supplier.PhoneNumber?.Trim()
            ?? string.Empty;

        supplier.Email =
            supplier.Email?.Trim()
            ?? string.Empty;

        supplier.Address =
            supplier.Address?.Trim()
            ?? string.Empty;
    }
}