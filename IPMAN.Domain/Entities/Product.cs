namespace IPMAN.Domain.Entities;

public class Product
{
    public int Id { get; set; }

    public string Barcode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public decimal CostPrice { get; set; }

    public decimal SellingPrice { get; set; }

    public int QuantityInStock { get; set; }

    public int ReorderLevel { get; set; } = 5;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public int? SupplierId { get; set; }

    public Supplier? Supplier { get; set; }

    public ICollection<StockMovement> StockMovements { get; set; }
    = new List<StockMovement>();
}