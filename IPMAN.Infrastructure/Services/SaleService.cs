using IPMAN.Application.Models;
using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace IPMAN.Infrastructure.Services;

public class SaleService : ISaleService
{
    private static readonly string[] SupportedPaymentMethods =
    {
        "Cash",
        "Mobile Money",
        "Card"
    };

    private readonly ApplicationDbContext _context;

    public SaleService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Sale?> CompleteSaleAsync(
     SaleRequest request)
    {
        ValidateRequest(request);

        string paymentMethod =
            NormalizePaymentMethod(
                request.PaymentMethod);

        var requestedItems = request.Items
            .GroupBy(item => item.ProductId)
            .Select(group => new SaleRequestItem
            {
                ProductId = group.Key,
                Quantity = group.Sum(item =>
                    item.Quantity)
            })
            .ToList();

        var executionStrategy =
            _context.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync(
            async () =>
            {
                // Remove tracked entities left by a previous retry attempt.
                _context.ChangeTracker.Clear();

                await using var transaction =
                    await _context.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                try
                {
                    var productIds = requestedItems
                        .Select(item =>
                            item.ProductId)
                        .ToList();

                    var products =
                        await _context.Products
                            .Where(product =>
                                productIds.Contains(
                                    product.Id))
                            .ToListAsync();

                    var productsById =
                        products.ToDictionary(
                            product =>
                                product.Id);

                    DateTime saleDate =
                        DateTime.Now;

                    var sale = new Sale
                    {
                        SaleNumber =
                            GenerateSaleNumber(
                                saleDate),

                        SaleDate =
                            saleDate,

                        PaymentMethod =
                            paymentMethod
                    };

                    decimal totalAmount = 0;

                    foreach (var requestItem
                             in requestedItems)
                    {
                        if (!productsById.TryGetValue(
                                requestItem.ProductId,
                                out var product))
                        {
                            throw new InvalidOperationException(
                                $"Product with ID {requestItem.ProductId} was not found.");
                        }

                        if (!product.IsActive)
                        {
                            throw new InvalidOperationException(
                                $"'{product.Name}' is no longer active.");
                        }

                        if (requestItem.Quantity <= 0)
                        {
                            throw new InvalidOperationException(
                                $"The quantity for '{product.Name}' must be greater than zero.");
                        }

                        if (product.QuantityInStock <
                            requestItem.Quantity)
                        {
                            throw new InvalidOperationException(
                                $"Not enough stock for '{product.Name}'. " +
                                $"Available: {product.QuantityInStock:N0}, " +
                                $"requested: {requestItem.Quantity:N0}.");
                        }

                        if (product.SellingPrice <= 0)
                        {
                            throw new InvalidOperationException(
                                $"'{product.Name}' has an invalid selling price.");
                        }

                        decimal lineTotal =
                            product.SellingPrice *
                            requestItem.Quantity;

                        sale.SaleItems.Add(
                            new SaleItem
                            {
                                ProductId =
                                    product.Id,

                                Quantity =
                                    requestItem.Quantity,

                                UnitCost =
                                    product.CostPrice,

                                UnitPrice =
                                    product.SellingPrice,

                                LineTotal =
                                    lineTotal
                            });

                        product.QuantityInStock -=
                            requestItem.Quantity;

                        totalAmount +=
                            lineTotal;
                    }

                    if (totalAmount <= 0)
                    {
                        throw new InvalidOperationException(
                            "The sale total must be greater than zero.");
                    }

                    decimal amountReceived;

                    if (IsCashPayment(
                            paymentMethod))
                    {
                        if (request.CashReceived <
                            totalAmount)
                        {
                            throw new InvalidOperationException(
                                $"The amount received is short by " +
                                $"GH₵{totalAmount - request.CashReceived:N2}.");
                        }

                        amountReceived =
                            request.CashReceived;
                    }
                    else
                    {
                        amountReceived =
                            totalAmount;
                    }

                    sale.TotalAmount =
                        totalAmount;

                    sale.CashReceived =
                        amountReceived;

                    sale.ChangeGiven =
                        IsCashPayment(
                            paymentMethod)
                            ? amountReceived -
                              totalAmount
                            : 0;

                    await _context.Sales
                        .AddAsync(sale);

                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    return sale;
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });
    }

    public async Task<List<Sale>> GetAllSalesAsync()
    {
        return await _context.Sales
            .AsNoTracking()
            .OrderByDescending(sale => sale.SaleDate)
            .ToListAsync();
    }

    public async Task<List<SaleItem>> GetSaleItemsAsync(
        int saleId)
    {
        if (saleId <= 0)
        {
            return new List<SaleItem>();
        }

        return await _context.SaleItems
            .AsNoTracking()
            .Where(item => item.SaleId == saleId)
            .Include(item => item.Product)
            .OrderBy(item => item.Id)
            .ToListAsync();
    }

    private static void ValidateRequest(
        SaleRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Items == null ||
            request.Items.Count == 0)
        {
            throw new InvalidOperationException(
                "The sale does not contain any items.");
        }

        if (request.Items.Any(item =>
                item.ProductId <= 0))
        {
            throw new InvalidOperationException(
                "The sale contains an invalid product.");
        }

        if (request.Items.Any(item =>
                item.Quantity <= 0))
        {
            throw new InvalidOperationException(
                "Every sale item must have a quantity greater than zero.");
        }

        if (request.CashReceived < 0)
        {
            throw new InvalidOperationException(
                "The amount received cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(
                request.PaymentMethod))
        {
            throw new InvalidOperationException(
                "A payment method is required.");
        }
    }

    private static string NormalizePaymentMethod(
        string paymentMethod)
    {
        string? supportedMethod =
            SupportedPaymentMethods.FirstOrDefault(method =>
                string.Equals(
                    method,
                    paymentMethod.Trim(),
                    StringComparison.OrdinalIgnoreCase));

        if (supportedMethod == null)
        {
            throw new InvalidOperationException(
                "The selected payment method is not supported.");
        }

        return supportedMethod;
    }

    private static bool IsCashPayment(
        string paymentMethod)
    {
        return string.Equals(
            paymentMethod,
            "Cash",
            StringComparison.OrdinalIgnoreCase);
    }

    private static string GenerateSaleNumber(
        DateTime saleDate)
    {
        // Milliseconds reduce the chance of duplicate invoice numbers.
        // A short GUID suffix protects simultaneous transactions.
        string suffix = Guid.NewGuid()
            .ToString("N")[..6]
            .ToUpperInvariant();

        return $"INV-{saleDate:yyyyMMddHHmmssfff}-{suffix}";
    }
}