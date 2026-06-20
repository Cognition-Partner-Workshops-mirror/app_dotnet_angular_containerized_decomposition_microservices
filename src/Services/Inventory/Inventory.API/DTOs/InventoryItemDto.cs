namespace Inventory.API.DTOs;

/// <summary>
/// Read DTO returned by GET endpoints. Maps from InventoryItem entity.
/// </summary>
public class InventoryItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string? ProductName { get; set; }
    public int QuantityOnHand { get; set; }
    public int ReorderLevel { get; set; }
    public int ReorderQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public string? WarehouseLocation { get; set; }
    public bool IsActive { get; set; }
    public bool IsDiscontinued { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }

    /// <summary>
    /// True when QuantityOnHand is at or below ReorderLevel.
    /// </summary>
    public bool IsLowStock => QuantityOnHand <= ReorderLevel;
}
