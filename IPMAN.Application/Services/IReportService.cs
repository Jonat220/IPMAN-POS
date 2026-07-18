using IPMAN.Application.Models;
using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public interface IReportService
{
    Task<List<Sale>> GetDailySalesAsync(
        DateTime date);

    Task<List<Sale>> GetSalesByDateRangeAsync(
        DateTime fromDate,
        DateTime toDate);

    Task<ProfitReportModel> GetProfitReportAsync(
        DateTime fromDate,
        DateTime toDate);

    Task<InventoryValuationSummaryModel>
        GetInventoryValuationAsync();
}