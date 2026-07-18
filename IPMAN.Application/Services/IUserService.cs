using IPMAN.Application.Models;
using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public interface IUserService
{
    Task<List<User>> GetAllAsync();

    Task<List<Role>> GetRolesAsync();

    Task AddAsync(
        UserRequest request);

    Task<User?> GetByIdAsync(
        int id);

    Task UpdateAsync(
        UserRequest request,
        int userId,
        int currentUserId);

    Task ToggleStatusAsync(
        int userId,
        int currentUserId);

    Task ResetPasswordAsync(
        int userId,
        string temporaryPassword);
}