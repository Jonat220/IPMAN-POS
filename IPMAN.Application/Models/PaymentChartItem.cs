namespace IPMAN.Application.Models;

public class PaymentChartItem
{
    public string PaymentMethod { get; set; } = string.Empty;

    public decimal Total { get; set; }
}