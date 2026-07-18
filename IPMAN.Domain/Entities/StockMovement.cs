namespace IPMAN.Domain.Entities;

public class StockMovement
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public string MovementType { get; set; } = string.Empty;

    /// <summary>
    /// The absolute quantity involved in the movement.
    /// </summary>
    public int Quantity { get; set; }

    public int PreviousStock { get; set; }

    public int NewStock { get; set; }

    public string Reason { get; set; } = string.Empty;

    public int? UserId { get; set; }

    public User? User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}