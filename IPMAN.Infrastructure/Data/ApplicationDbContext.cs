using IPMAN.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IPMAN.Infrastructure.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<StockMovement> StockMovements =>
        Set<StockMovement>();

    public DbSet<Sale> Sales => Set<Sale>();

    public DbSet<SaleItem> SaleItems => Set<SaleItem>();

    public DbSet<Company> Companies => Set<Company>();

    public int? UserId { get; set; }

    public User? User { get; set; }
    protected override void OnModelCreating(
    ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<StockMovement>()
            .HasOne(movement => movement.Product)
            .WithMany(product => product.StockMovements)
            .HasForeignKey(movement => movement.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<StockMovement>()
            .HasOne(movement => movement.User)
            .WithMany(user => user.StockMovements)
            .HasForeignKey(movement => movement.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<StockMovement>()
            .Property(movement => movement.MovementType)
            .HasMaxLength(50)
            .IsRequired();

        modelBuilder.Entity<StockMovement>()
            .Property(movement => movement.Reason)
            .HasMaxLength(300);

        modelBuilder.Entity<Product>()
            .Property(product => product.CostPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Product>()
            .Property(product => product.SellingPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Sale>()
            .Property(sale => sale.TotalAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Sale>()
            .Property(sale => sale.CashReceived)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Sale>()
            .Property(sale => sale.ChangeGiven)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SaleItem>()
            .Property(item => item.UnitCost)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SaleItem>()
            .Property(item => item.UnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SaleItem>()
            .Property(item => item.LineTotal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SaleItem>()
            .Ignore(item => item.LineCost);

        modelBuilder.Entity<SaleItem>()
            .Ignore(item => item.LineProfit);
    }
}