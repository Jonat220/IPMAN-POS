namespace IPMAN.Domain.Entities;

public class Company
{
    public int Id { get; set; }

    public string BusinessName { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string TinNumber { get; set; } = string.Empty;

    public string VatNumber { get; set; } = string.Empty;

    public string ReceiptFooter { get; set; } =
        "Thank you for shopping with us!";

    public string? LogoPath { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}