using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IPMAN.Infrastructure.Services;

public class CategoryService : ICategoryService
{
    private readonly ApplicationDbContext _context;

    public CategoryService(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Category>>
        GetAllAsync()
    {
        return await _context.Categories
            .AsNoTracking()
            .Where(category =>
                category.IsActive)
            .OrderBy(category =>
                category.Name)
            .ToListAsync();
    }

    public async Task AddAsync(
        string name)
    {
        string normalizedName =
            NormalizeAndValidateName(name);

        bool activeCategoryExists =
            await _context.Categories
                .AnyAsync(category =>
                    category.IsActive &&
                    category.Name.ToLower() ==
                        normalizedName.ToLower());

        if (activeCategoryExists)
        {
            throw new InvalidOperationException(
                "A category with this name already exists.");
        }

        var inactiveCategory =
            await _context.Categories
                .FirstOrDefaultAsync(category =>
                    !category.IsActive &&
                    category.Name.ToLower() ==
                        normalizedName.ToLower());

        if (inactiveCategory != null)
        {
            inactiveCategory.Name =
                normalizedName;

            inactiveCategory.IsActive =
                true;

            await _context.SaveChangesAsync();
            return;
        }

        var category = new Category
        {
            Name = normalizedName,
            IsActive = true
        };

        await _context.Categories
            .AddAsync(category);

        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(
        Category category)
    {
        if (category == null)
        {
            throw new ArgumentNullException(
                nameof(category));
        }

        if (category.Id <= 0)
        {
            throw new InvalidOperationException(
                "Select a valid category.");
        }

        string normalizedName =
            NormalizeAndValidateName(
                category.Name);

        var existingCategory =
            await _context.Categories
                .FirstOrDefaultAsync(existing =>
                    existing.Id == category.Id &&
                    existing.IsActive);

        if (existingCategory == null)
        {
            throw new InvalidOperationException(
                "The selected category could not be found.");
        }

        bool duplicateExists =
            await _context.Categories
                .AnyAsync(otherCategory =>
                    otherCategory.IsActive &&
                    otherCategory.Id != category.Id &&
                    otherCategory.Name.ToLower() ==
                        normalizedName.ToLower());

        if (duplicateExists)
        {
            throw new InvalidOperationException(
                "Another category already uses this name.");
        }

        existingCategory.Name =
            normalizedName;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(
        Category category)
    {
        if (category == null)
        {
            throw new ArgumentNullException(
                nameof(category));
        }

        var existingCategory =
            await _context.Categories
                .FirstOrDefaultAsync(existing =>
                    existing.Id == category.Id &&
                    existing.IsActive);

        if (existingCategory == null)
        {
            throw new InvalidOperationException(
                "The selected category could not be found.");
        }

        bool hasActiveProducts =
            await _context.Products
                .AnyAsync(product =>
                    product.IsActive &&
                    product.CategoryId ==
                        existingCategory.Id);

        if (hasActiveProducts)
        {
            throw new InvalidOperationException(
                "This category cannot be deactivated because " +
                "it is assigned to one or more active products.\n\n" +
                "Move those products to another category first.");
        }

        existingCategory.IsActive =
            false;

        await _context.SaveChangesAsync();
    }

    private static string NormalizeAndValidateName(
        string name)
    {
        string normalizedName =
            name?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(
                normalizedName))
        {
            throw new InvalidOperationException(
                "Category name is required.");
        }

        if (normalizedName.Length < 2)
        {
            throw new InvalidOperationException(
                "Category name must contain at least 2 characters.");
        }

        if (normalizedName.Length > 100)
        {
            throw new InvalidOperationException(
                "Category name cannot exceed 100 characters.");
        }

        return normalizedName;
    }
}