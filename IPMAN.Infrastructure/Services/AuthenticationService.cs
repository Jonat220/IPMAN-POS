using IPMAN.Application.Security;
using IPMAN.Application.Services;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IPMAN.Infrastructure.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly ApplicationDbContext _context;
    private readonly UserSession _userSession;

    public AuthenticationService(
        ApplicationDbContext context,
        UserSession userSession)
    {
        _context = context;
        _userSession = userSession;
    }

    public async Task<bool> LoginAsync(string username, string password)
    {
        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Username == username && u.IsActive);

        if (user == null)
            return false;

        bool isValidPassword = PasswordHasher.VerifyPassword(
            password,
            user.PasswordHash,
            user.PasswordSalt);

        if (!isValidPassword)
            return false;

        _userSession.CurrentUser = user;

        return true;
    }
}