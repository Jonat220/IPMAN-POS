using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public interface IProductService
{
    Task<List<Product>> GetAllAsync();

    Task AddAsync(Product product);

    Task UpdateAsync(Product product);

    Task DeleteAsync(Product product);
}