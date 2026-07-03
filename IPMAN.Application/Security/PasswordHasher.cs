using System.Security.Cryptography;
using System.Text;

namespace IPMAN.Application.Security;

public static class PasswordHasher
{
    public static (string Hash, string Salt) HashPassword(string password)
    {
        byte[] saltBytes = RandomNumberGenerator.GetBytes(32);
        string salt = Convert.ToBase64String(saltBytes);

        string hash = ComputeHash(password, salt);

        return (hash, salt);
    }

    public static bool VerifyPassword(string password, string storedHash, string storedSalt)
    {
        string hash = ComputeHash(password, storedSalt);

        return hash == storedHash;
    }

    private static string ComputeHash(string password, string salt)
    {
        using var sha256 = SHA256.Create();

        string combined = password + salt;
        byte[] bytes = Encoding.UTF8.GetBytes(combined);
        byte[] hashBytes = sha256.ComputeHash(bytes);

        return Convert.ToBase64String(hashBytes);
    }
}