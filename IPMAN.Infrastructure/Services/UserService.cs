using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using IPMAN.Application.Models;
using System.Security.Cryptography;
using System.Text;

namespace IPMAN.Infrastructure.Services;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;

    public UserService(ApplicationDbContext context)
    {
        _context = context;
    }
    public async Task ToggleStatusAsync(int userId)
    {
        var user = await _context.Users.FindAsync(userId);

        if (user == null)
            throw new Exception("User not found.");

        user.IsActive = !user.IsActive;

        await _context.SaveChangesAsync();
    }

    public async Task<List<User>> GetAllAsync()
    {
        return await _context.Users
            .Include(u => u.Role)
            .OrderBy(u => u.FullName)
            .ToListAsync();
    }

    public async Task<List<Role>> GetRolesAsync()
    {
        return await _context.Roles
            .OrderBy(r => r.Name)
            .ToListAsync();
    }
    public async Task AddAsync(UserRequest request)
    {
        bool exists = await _context.Users
            .AnyAsync(u => u.Username.ToLower() == request.Username.ToLower());

        if (exists)
            throw new Exception("Username already exists.");

        byte[] saltBytes = RandomNumberGenerator.GetBytes(16);
        string salt = Convert.ToBase64String(saltBytes);

        using var sha256 = SHA256.Create();

        byte[] hashBytes = sha256.ComputeHash(
            Encoding.UTF8.GetBytes(request.Password + salt));

        string hash = Convert.ToBase64String(hashBytes);

        var user = new User
        {
            FullName = request.FullName,
            Username = request.Username,
            PasswordHash = hash,
            PasswordSalt = salt,
            RoleId = request.RoleId,
            IsActive = request.IsActive
        };

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
    }
    public async Task<User?> GetByIdAsync(int id)
    {
        return await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task UpdateAsync(UserRequest request, int userId)
    {
        var user = await _context.Users.FindAsync(userId);

        if (user == null)
            throw new Exception("User not found.");

        bool usernameExists = await _context.Users
            .AnyAsync(u =>
                u.Id != userId &&
                u.Username.ToLower() == request.Username.ToLower());

        if (usernameExists)
            throw new Exception("Username already exists.");

        user.FullName = request.FullName.Trim();
        user.Username = request.Username.Trim();
        user.RoleId = request.RoleId;
        user.IsActive = request.IsActive;

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            byte[] saltBytes = RandomNumberGenerator.GetBytes(16);
            string salt = Convert.ToBase64String(saltBytes);

            using var sha256 = SHA256.Create();

            byte[] hashBytes = sha256.ComputeHash(
                Encoding.UTF8.GetBytes(request.Password + salt));

            user.PasswordSalt = salt;
            user.PasswordHash = Convert.ToBase64String(hashBytes);
        }

        await _context.SaveChangesAsync();
    }
}