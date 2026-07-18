using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public interface ISupplierService
{
    Task<List<Supplier>> GetAllAsync();

    Task<List<Supplier>> SearchAsync(
        string searchText);

    Task AddAsync(
        Supplier supplier);

    Task UpdateAsync(
        Supplier supplier);

    Task DeleteAsync(
        Supplier supplier);

    Task<bool> SupplierExistsAsync(
        string supplierName,
        int? excludeSupplierId = null);
}