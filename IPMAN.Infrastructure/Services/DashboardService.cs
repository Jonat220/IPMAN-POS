using IPMAN.Application.Services;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IPMAN.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _context;

    public DashboardService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int> GetCategoryCountAsync()
    {
        return await _context.Categories.CountAsync(c => c.IsActive);
    }
}