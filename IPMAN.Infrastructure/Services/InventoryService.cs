using IPMAN.Application.Common;
using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace IPMAN.Infrastructure.Services;

public class InventoryService : IInventoryService
{
    private static readonly string[] SupportedMovementTypes =
    {
        StockMovementTypes.StockIn,
        StockMovementTypes.StockOut,
        StockMovementTypes.CustomerReturn,
        StockMovementTypes.StockTake
    };

    private readonly ApplicationDbContext _context;

    public InventoryService(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task SaveMovementAsync(
    int productId,
    string movementType,
    int quantity,
    string reason,
    int? userId)
    {
        ValidateMovementRequest(
            productId,
            movementType,
            quantity,
            reason);

        string normalizedMovementType =
            NormalizeMovementType(movementType);

        string normalizedReason =
            reason.Trim();

        var executionStrategy =
            _context.Database.CreateExecutionStrategy();

        await executionStrategy.ExecuteAsync(async () =>
        {
            // Remove tracked entities left by a previous retry attempt.
            _context.ChangeTracker.Clear();

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var product = await _context.Products
                    .FirstOrDefaultAsync(item =>
                        item.Id == productId &&
                        item.IsActive);

                if (product == null)
                {
                    throw new InvalidOperationException(
                        "The selected product could not be found or is inactive.");
                }

                if (!userId.HasValue ||
                    userId.Value <= 0)
                {
                    throw new InvalidOperationException(
                        "A logged-in user is required to record stock movements.");
                }

                bool userExists =
                    await _context.Users
                        .AsNoTracking()
                        .AnyAsync(user =>
                            user.Id == userId.Value &&
                            user.IsActive);

                if (!userExists)
                {
                    throw new InvalidOperationException(
                        "The current user could not be verified.");
                }

                int previousStock =
                    product.QuantityInStock;

                int newStock;

                switch (normalizedMovementType)
                {
                    case StockMovementTypes.StockIn:
                    case StockMovementTypes.CustomerReturn:
                        try
                        {
                            newStock = checked(
                                previousStock + quantity);
                        }
                        catch (OverflowException)
                        {
                            throw new InvalidOperationException(
                                "The resulting stock quantity is too large.");
                        }

                        if (newStock > 10_000_000)
                        {
                            throw new InvalidOperationException(
                                "The resulting stock quantity is unreasonably high.");
                        }

                        break;

                    case StockMovementTypes.StockOut:
                        if (quantity > previousStock)
                        {
                            throw new InvalidOperationException(
                                $"Insufficient stock for '{product.Name}'.\n\n" +
                                $"Available: {previousStock:N0}\n" +
                                $"Requested: {quantity:N0}");
                        }

                        newStock =
                            previousStock - quantity;

                        break;

                    case StockMovementTypes.StockTake:
                        newStock = quantity;

                        if (newStock == previousStock)
                        {
                            throw new InvalidOperationException(
                                "The physical stock count matches the current stock.\n\n" +
                                "No stock adjustment is required.");
                        }

                        break;

                    default:
                        throw new InvalidOperationException(
                            "The selected stock movement type is invalid.");
                }

                int movementQuantity =
                    normalizedMovementType ==
                    StockMovementTypes.StockTake
                        ? Math.Abs(newStock - previousStock)
                        : quantity;

                product.QuantityInStock =
                    newStock;

                var movement = new StockMovement
                {
                    ProductId = product.Id,
                    MovementType = normalizedMovementType,
                    Quantity = movementQuantity,
                    PreviousStock = previousStock,
                    NewStock = newStock,
                    Reason = normalizedReason,
                    UserId = userId.Value,
                    CreatedAt = DateTime.Now
                };

                await _context.StockMovements
                    .AddAsync(movement);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }

    public async Task<List<Product>> GetProductsAsync()
    {
        return await _context.Products
            .AsNoTracking()
            .Where(product =>
                product.IsActive)
            .OrderBy(product =>
                product.Name)
            .ToListAsync();
    }

    public async Task<List<StockMovement>>
        GetStockHistoryAsync(
            int productId)
    {
        if (productId <= 0)
        {
            return new List<StockMovement>();
        }

        return await _context.StockMovements
            .AsNoTracking()
            .Include(movement =>
                movement.Product)
            .Include(movement =>
                movement.User)
            .Where(movement =>
                movement.ProductId == productId)
            .OrderByDescending(movement =>
                movement.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<StockMovement>>
        GetAllStockHistoryAsync()
    {
        return await _context.StockMovements
            .AsNoTracking()
            .Include(movement =>
                movement.Product)
            .Include(movement =>
                movement.User)
            .OrderByDescending(movement =>
                movement.CreatedAt)
            .ToListAsync();
    }

    private static void ValidateMovementRequest(
        int productId,
        string movementType,
        int quantity,
        string reason)
    {
        if (productId <= 0)
        {
            throw new InvalidOperationException(
                "Select a valid product.");
        }

        if (string.IsNullOrWhiteSpace(
                movementType))
        {
            throw new InvalidOperationException(
                "Select a stock movement type.");
        }

        if (quantity < 0)
        {
            throw new InvalidOperationException(
                "Quantity cannot be negative.");
        }

        string normalizedMovementType =
            NormalizeMovementType(movementType);

        if (normalizedMovementType !=
                StockMovementTypes.StockTake &&
            quantity == 0)
        {
            throw new InvalidOperationException(
                "Quantity must be greater than zero.");
        }

        if (quantity > 10_000_000)
        {
            throw new InvalidOperationException(
                "Quantity is unreasonably high.");
        }

        if (normalizedMovementType ==
                StockMovementTypes.StockTake &&
            string.IsNullOrWhiteSpace(reason))
        {
            throw new InvalidOperationException(
                "Enter a reason for the stock take.");
        }

        if (normalizedMovementType ==
                StockMovementTypes.StockOut &&
            string.IsNullOrWhiteSpace(reason))
        {
            throw new InvalidOperationException(
                "Enter a reason for removing stock.");
        }

        if (reason?.Trim().Length > 300)
        {
            throw new InvalidOperationException(
                "Reason cannot exceed 300 characters.");
        }
    }

    private static string NormalizeMovementType(
        string movementType)
    {
        string? supportedType =
            SupportedMovementTypes
                .FirstOrDefault(type =>
                    string.Equals(
                        type,
                        movementType.Trim(),
                        StringComparison.OrdinalIgnoreCase));

        if (supportedType == null)
        {
            throw new InvalidOperationException(
                "The selected stock movement type is not supported.");
        }

        return supportedType;
    }
}