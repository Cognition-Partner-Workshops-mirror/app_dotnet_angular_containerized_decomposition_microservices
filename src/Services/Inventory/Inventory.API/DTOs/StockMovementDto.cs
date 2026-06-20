namespace Inventory.API.DTOs;

/// <summary>
/// Read DTO for stock movement history entries.
/// </summary>
public class StockMovementDto
{
    public int Id { get; set; }
    public int InventoryItemId { get; set; }
    public string MovementType { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string? Reason { get; set; }
    public string? ReferenceNumber { get; set; }
    public DateTime MovementDate { get; set; }
    public string? PerformedBy { get; set; }
}
