using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public interface ICompanyService
{
    Task<Company?> GetCompanyAsync();

    Task SaveCompanyAsync(Company company);
}