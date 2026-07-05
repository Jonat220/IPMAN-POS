namespace IPMAN.Application.Models;

public class SaleRequest
{
    public decimal CashReceived { get; set; }

    public List<SaleRequestItem> Items { get; set; } = new();
}