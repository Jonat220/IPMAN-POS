namespace IPMAN.POS.UI.Models;

public class CartItem
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    // Percentage discount (0–100)
    public decimal DiscountPercent { get; set; }

    // Amount deducted from one line
    public decimal DiscountAmount =>
        (UnitPrice * Quantity) * (DiscountPercent / 100);

    // Final total after discount
    public decimal LineTotal =>
        (UnitPrice * Quantity) - DiscountAmount;
}