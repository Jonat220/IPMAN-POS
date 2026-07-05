using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public interface ISaleService
{
    Task CompleteSaleAsync(
        Sale sale,
        List<SaleItem> saleItems);
}