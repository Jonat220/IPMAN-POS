using IPMAN.Application.Models;

namespace IPMAN.Application.Services;

public interface ISaleService
{
    Task<bool> CompleteSaleAsync(SaleRequest request);
}