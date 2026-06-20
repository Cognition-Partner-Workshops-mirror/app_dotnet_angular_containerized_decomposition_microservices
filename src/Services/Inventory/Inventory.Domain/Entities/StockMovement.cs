using System.ComponentModel.DataAnnotations;

namespace Inventory.Domain.Entities;

/// <summary>
/// Tracks every stock-level change (receipt, issue, adjustment) for audit
/// and inventory reconciliation purposes.
/// </summary>
public class StockMovement
{
    public int Id { get; set; }

    public int InventoryItemId { get; set; }

    public InventoryItem? InventoryItem { get; set; }

    public MovementType MovementType { get; set; }

    /// <summary>
    /// Positive for receipts/adjustments-in, negative for issues/adjustments-out.
    /// </summary>
    public int Quantity { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }

    [MaxLength(100)]
    public string? ReferenceNumber { get; set; }

    public DateTime MovementDate { get; set; } = DateTime.UtcNow;

    [MaxLength(40)]
    public string? PerformedBy { get; set; }
}

/// <summary>
/// Categorizes stock movements for reporting and auditing.
/// </summary>
public enum MovementType
{
    Receipt = 0,
    Issue = 1,
    AdjustmentIn = 2,
    AdjustmentOut = 3,
    Return = 4,
    Transfer = 5
}
