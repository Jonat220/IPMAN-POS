namespace IPMAN.Application.Models;

public class ProfitReportModel
{
    public decimal Revenue { get; set; }

    public decimal CostOfGoodsSold { get; set; }

    public decimal GrossProfit { get; set; }

    public decimal ProfitMargin { get; set; }

    public int TotalTransactions { get; set; }

    public int TotalItemsSold { get; set; }
}