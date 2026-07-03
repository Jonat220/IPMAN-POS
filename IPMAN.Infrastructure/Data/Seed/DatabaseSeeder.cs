using IPMAN.Application.Security;
using IPMAN.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IPMAN.Infrastructure.Data.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        // Apply any pending migrations
        await context.Database.MigrateAsync();

        // Seed Roles
        if (!await context.Roles.AnyAsync())
        {
            var roles = new List<Role>
            {
                new Role { Name = "Administrator" },
                new Role { Name = "Manager" },
                new Role { Name = "Cashier" },
                new Role { Name = "Storekeeper" }
            };

            await context.Roles.AddRangeAsync(roles);
            await context.SaveChangesAsync();
        }

        // Seed Default Administrator
        if (!await context.Users.AnyAsync())
        {
            var adminRole = await context.Roles
                .FirstAsync(r => r.Name == "Administrator");

            var (hash, salt) = PasswordHasher.HashPassword("admin123");

            var admin = new User
            {
                FullName = "System Administrator",
                Username = "admin",
                PasswordHash = hash,
                PasswordSalt = salt,
                RoleId = adminRole.Id,
                IsActive = true
            };

            await context.Users.AddAsync(admin);
            await context.SaveChangesAsync();
        }
    }
}