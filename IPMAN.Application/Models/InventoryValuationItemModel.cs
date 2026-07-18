namespace IPMAN.Application.Models;

public class InventoryValuationItemModel
{
    public int ProductId { get; set; }

    public string Barcode { get; set; } =
        string.Empty;

    public string ProductName { get; set; } =
        string.Empty;

    public string CategoryName { get; set; } =
        string.Empty;

    public int QuantityInStock { get; set; }

    public int ReorderLevel { get; set; }

    public decimal UnitCost { get; set; }

    public decimal SellingPrice { get; set; }

    public decimal CostValue =>
        UnitCost * QuantityInStock;

    public decimal RetailValue =>
        SellingPrice * QuantityInStock;

    public decimal PotentialProfit =>
        RetailValue - CostValue;

    public string StockStatus
    {
        get
        {
            if (QuantityInStock <= 0)
                return "Out of Stock";

            if (QuantityInStock <= ReorderLevel)
                return "Low Stock";

            return "Healthy";
        }
    }
}