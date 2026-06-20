using System.ComponentModel.DataAnnotations;

namespace Inventory.Domain.Entities;

/// <summary>
/// Represents stock tracking for a product, decomposed from the monolith's
/// Product.UnitsInStock / BuyingPrice / IsActive / IsDiscontinued fields.
/// </summary>
public class InventoryItem
{
    public int Id { get; set; }

    /// <summary>
    /// Foreign key referencing the Product service's product identifier.
    /// </summary>
    public int ProductId { get; set; }

    [Required]
    [MaxLength(200)]
    public required string Sku { get; set; }

    [MaxLength(200)]
    public string? ProductName { get; set; }

    public int QuantityOnHand { get; set; }

    public int ReorderLevel { get; set; }

    public int ReorderQuantity { get; set; }

    /// <summary>
    /// Per-unit cost used for inventory valuation (was Product.BuyingPrice).
    /// </summary>
    public decimal UnitCost { get; set; }

    [MaxLength(100)]
    public string? WarehouseLocation { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDiscontinued { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedDate { get; set; } = DateTime.UtcNow;

    [MaxLength(40)]
    public string? CreatedBy { get; set; }

    [MaxLength(40)]
    public string? UpdatedBy { get; set; }

    public ICollection<StockMovement> StockMovements { get; set; } = [];
}
