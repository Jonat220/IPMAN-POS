using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public interface IReportService
{
    Task<List<Sale>> GetDailySalesAsync(DateTime date);
}