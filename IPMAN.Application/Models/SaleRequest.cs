namespace IPMAN.Application.Models;

public class SaleRequest
{
    public decimal CashReceived { get; set; }

    public string PaymentMethod { get; set; } = "Cash";

    public List<SaleRequestItem> Items { get; set; } = new();
}