namespace IPMAN.Application.Models;

public class InventoryValuationSummaryModel
{
    public List<InventoryValuationItemModel> Items { get; set; }
        = new();

    public int TotalProducts { get; set; }

    public int TotalUnits { get; set; }

    public int LowStockProducts { get; set; }

    public int OutOfStockProducts { get; set; }

    public decimal TotalCostValue { get; set; }

    public decimal TotalRetailValue { get; set; }

    public decimal PotentialProfit { get; set; }
}