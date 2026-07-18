using IPMAN.Application.Models;
using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace IPMAN.Infrastructure.Services;

public class UserService : IUserService
{
    private const string AdministratorRoleName =
        "Administrator";

    private readonly ApplicationDbContext _context;

    public UserService(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<User>> GetAllAsync()
    {
        return await _context.Users
            .AsNoTracking()
            .Include(user => user.Role)
            .OrderBy(user => user.FullName)
            .ToListAsync();
    }

    public async Task<List<Role>> GetRolesAsync()
    {
        return await _context.Roles
            .AsNoTracking()
            .OrderBy(role => role.Name)
            .ToListAsync();
    }

    public async Task<User?> GetByIdAsync(
        int id)
    {
        if (id <= 0)
            return null;

        return await _context.Users
            .AsNoTracking()
            .Include(user => user.Role)
            .FirstOrDefaultAsync(user =>
                user.Id == id);
    }

    public async Task AddAsync(
        UserRequest request)
    {
        ValidateRequest(
            request,
            passwordRequired: true);

        NormalizeRequest(request);

        await EnsureRoleExistsAsync(
            request.RoleId);

        bool usernameExists =
            await UsernameExistsAsync(
                request.Username);

        if (usernameExists)
        {
            throw new InvalidOperationException(
                "Username already exists.");
        }

        CreatePasswordHash(
            request.Password,
            out string passwordHash,
            out string passwordSalt);

        var user = new User
        {
            FullName = request.FullName,
            Username = request.Username,
            PasswordHash = passwordHash,
            PasswordSalt = passwordSalt,
            RoleId = request.RoleId,
            IsActive = request.IsActive,
            CreatedAt = DateTime.Now
        };

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(
        UserRequest request,
        int userId,
        int currentUserId)
    {
        if (userId <= 0)
        {
            throw new InvalidOperationException(
                "Select a valid user.");
        }

        if (currentUserId <= 0)
        {
            throw new InvalidOperationException(
                "The current user session could not be verified.");
        }

        ValidateRequest(
            request,
            passwordRequired: false);

        NormalizeRequest(request);

        await EnsureRoleExistsAsync(
            request.RoleId);

        var user = await _context.Users
            .Include(existing => existing.Role)
            .FirstOrDefaultAsync(existing =>
                existing.Id == userId);

        if (user == null)
        {
            throw new InvalidOperationException(
                "The selected user could not be found.");
        }

        bool usernameExists =
            await UsernameExistsAsync(
                request.Username,
                userId);

        if (usernameExists)
        {
            throw new InvalidOperationException(
                "Another user already uses this username.");
        }

        var requestedRole =
            await _context.Roles
                .AsNoTracking()
                .FirstAsync(role =>
                    role.Id == request.RoleId);

        bool currentlyAdministrator =
            string.Equals(
                user.Role?.Name,
                AdministratorRoleName,
                StringComparison.OrdinalIgnoreCase);

        bool willRemainAdministrator =
            string.Equals(
                requestedRole.Name,
                AdministratorRoleName,
                StringComparison.OrdinalIgnoreCase);

        if (user.Id == currentUserId &&
            !request.IsActive)
        {
            throw new InvalidOperationException(
                "You cannot deactivate your own account.");
        }

        if (currentlyAdministrator &&
            (!request.IsActive ||
             !willRemainAdministrator))
        {
            await EnsureAnotherAdministratorExistsAsync(
                user.Id);
        }

        user.FullName =
            request.FullName;

        user.Username =
            request.Username;

        user.RoleId =
            request.RoleId;

        user.IsActive =
            request.IsActive;

        if (!string.IsNullOrWhiteSpace(
                request.Password))
        {
            ValidatePassword(
                request.Password);

            CreatePasswordHash(
                request.Password,
                out string passwordHash,
                out string passwordSalt);

            user.PasswordHash =
                passwordHash;

            user.PasswordSalt =
                passwordSalt;
        }

        await _context.SaveChangesAsync();
    }

    public async Task ToggleStatusAsync(
        int userId,
        int currentUserId)
    {
        if (userId <= 0 ||
            currentUserId <= 0)
        {
            throw new InvalidOperationException(
                "A valid user is required.");
        }

        var user = await _context.Users
            .Include(existing => existing.Role)
            .FirstOrDefaultAsync(existing =>
                existing.Id == userId);

        if (user == null)
        {
            throw new InvalidOperationException(
                "The selected user could not be found.");
        }

        if (user.Id == currentUserId &&
            user.IsActive)
        {
            throw new InvalidOperationException(
                "You cannot deactivate your own account.");
        }

        bool isAdministrator =
            string.Equals(
                user.Role?.Name,
                AdministratorRoleName,
                StringComparison.OrdinalIgnoreCase);

        if (user.IsActive &&
            isAdministrator)
        {
            await EnsureAnotherAdministratorExistsAsync(
                user.Id);
        }

        user.IsActive =
            !user.IsActive;

        await _context.SaveChangesAsync();
    }

    public async Task ResetPasswordAsync(
        int userId,
        string temporaryPassword)
    {
        if (userId <= 0)
        {
            throw new InvalidOperationException(
                "Select a valid user.");
        }

        ValidatePassword(
            temporaryPassword);

        var user = await _context.Users
            .FirstOrDefaultAsync(existing =>
                existing.Id == userId);

        if (user == null)
        {
            throw new InvalidOperationException(
                "The selected user could not be found.");
        }

        CreatePasswordHash(
            temporaryPassword,
            out string passwordHash,
            out string passwordSalt);

        user.PasswordHash =
            passwordHash;

        user.PasswordSalt =
            passwordSalt;

        await _context.SaveChangesAsync();
    }

    private async Task<bool> UsernameExistsAsync(
        string username,
        int? excludeUserId = null)
    {
        string comparisonUsername =
            username.Trim().ToUpper();

        return await _context.Users
            .AsNoTracking()
            .AnyAsync(user =>
                user.Username.Trim().ToUpper() ==
                    comparisonUsername &&
                (!excludeUserId.HasValue ||
                 user.Id != excludeUserId.Value));
    }

    private async Task EnsureRoleExistsAsync(
        int roleId)
    {
        if (roleId <= 0)
        {
            throw new InvalidOperationException(
                "Select a valid role.");
        }

        bool roleExists =
            await _context.Roles
                .AsNoTracking()
                .AnyAsync(role =>
                    role.Id == roleId);

        if (!roleExists)
        {
            throw new InvalidOperationException(
                "The selected role could not be found.");
        }
    }

    private async Task EnsureAnotherAdministratorExistsAsync(
        int excludedUserId)
    {
        int otherActiveAdministrators =
            await _context.Users
                .AsNoTracking()
                .CountAsync(user =>
                    user.Id != excludedUserId &&
                    user.IsActive &&
                    user.Role != null &&
                    user.Role.Name ==
                        AdministratorRoleName);

        if (otherActiveAdministrators == 0)
        {
            throw new InvalidOperationException(
                "The last active Administrator cannot be " +
                "deactivated or assigned another role.");
        }
    }

    private static void ValidateRequest(
        UserRequest request,
        bool passwordRequired)
    {
        ArgumentNullException.ThrowIfNull(request);

        string fullName =
            request.FullName?.Trim()
            ?? string.Empty;

        string username =
            request.Username?.Trim()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new InvalidOperationException(
                "Full name is required.");
        }

        if (fullName.Length < 2 ||
            fullName.Length > 150)
        {
            throw new InvalidOperationException(
                "Full name must contain between 2 and 150 characters.");
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            throw new InvalidOperationException(
                "Username is required.");
        }

        if (username.Length < 3 ||
            username.Length > 50)
        {
            throw new InvalidOperationException(
                "Username must contain between 3 and 50 characters.");
        }

        if (username.Any(char.IsWhiteSpace))
        {
            throw new InvalidOperationException(
                "Username cannot contain spaces.");
        }

        if (passwordRequired ||
            !string.IsNullOrWhiteSpace(request.Password))
        {
            ValidatePassword(
                request.Password);
        }

        if (request.RoleId <= 0)
        {
            throw new InvalidOperationException(
                "Select a valid role.");
        }
    }

    private static void ValidatePassword(
        string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Password is required.");
        }

        if (password.Length < 6)
        {
            throw new InvalidOperationException(
                "Password must contain at least 6 characters.");
        }

        if (password.Length > 128)
        {
            throw new InvalidOperationException(
                "Password cannot exceed 128 characters.");
        }
    }

    private static void NormalizeRequest(
        UserRequest request)
    {
        request.FullName =
            request.FullName.Trim();

        request.Username =
            request.Username.Trim();
    }

    private static void CreatePasswordHash(
        string password,
        out string hash,
        out string salt)
    {
        byte[] saltBytes =
            RandomNumberGenerator.GetBytes(16);

        salt =
            Convert.ToBase64String(saltBytes);

        using var sha256 =
            SHA256.Create();

        byte[] hashBytes =
            sha256.ComputeHash(
                Encoding.UTF8.GetBytes(
                    password + salt));

        hash =
            Convert.ToBase64String(hashBytes);
    }
}