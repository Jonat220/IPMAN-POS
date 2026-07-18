namespace IPMAN.Domain.Entities;

public class Sale
{
    public int Id { get; set; }

    public string SaleNumber { get; set; } = string.Empty;

    public DateTime SaleDate { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal CashReceived { get; set; }

    public decimal ChangeGiven { get; set; }

    public string PaymentMethod { get; set; } = "Cash";

    public ICollection<SaleItem> SaleItems { get; set; }
        = new List<SaleItem>();
}