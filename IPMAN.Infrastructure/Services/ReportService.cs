using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IPMAN.Infrastructure.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Sale>> GetDailySalesAsync(DateTime date)
    {
        DateTime start = date.Date;
        DateTime end = start.AddDays(1);

        return await _context.Sales
            .Where(s => s.SaleDate >= start &&
                        s.SaleDate < end)
            .OrderBy(s => s.SaleDate)
            .ToListAsync();
    }
}