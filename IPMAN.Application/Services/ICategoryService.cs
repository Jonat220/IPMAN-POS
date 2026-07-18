using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public interface ICategoryService
{
    Task<List<Category>> GetAllAsync();

    Task AddAsync(
        string name);

    Task UpdateAsync(
        Category category);

    Task DeleteAsync(
        Category category);
}