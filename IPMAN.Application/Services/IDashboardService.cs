namespace IPMAN.Application.Services;

public interface IDashboardService
{
    Task<int> GetCategoryCountAsync();
}