using IPMAN.Application.Models;
using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public interface ISaleService
{
    Task<Sale?> CompleteSaleAsync(SaleRequest request);

    Task<List<Sale>> GetAllSalesAsync();

    Task<List<SaleItem>> GetSaleItemsAsync(int saleId);
}