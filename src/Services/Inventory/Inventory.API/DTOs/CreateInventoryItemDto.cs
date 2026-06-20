using System.ComponentModel.DataAnnotations;

namespace Inventory.API.DTOs;

/// <summary>
/// Write DTO for creating a new inventory item.
/// </summary>
public class CreateInventoryItemDto
{
    [Required]
    public int ProductId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Sku { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? ProductName { get; set; }

    [Range(0, int.MaxValue)]
    public int QuantityOnHand { get; set; }

    [Range(0, int.MaxValue)]
    public int ReorderLevel { get; set; }

    [Range(1, int.MaxValue)]
    public int ReorderQuantity { get; set; }

    [Range(0, double.MaxValue)]
    public decimal UnitCost { get; set; }

    [MaxLength(100)]
    public string? WarehouseLocation { get; set; }
}
