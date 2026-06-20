using System.ComponentModel.DataAnnotations;

namespace Inventory.API.DTOs;

/// <summary>
/// Write DTO for updating an existing inventory item.
/// </summary>
public class UpdateInventoryItemDto
{
    [MaxLength(200)]
    public string? ProductName { get; set; }

    [Range(0, int.MaxValue)]
    public int? ReorderLevel { get; set; }

    [Range(1, int.MaxValue)]
    public int? ReorderQuantity { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? UnitCost { get; set; }

    [MaxLength(100)]
    public string? WarehouseLocation { get; set; }

    public bool? IsActive { get; set; }

    public bool? IsDiscontinued { get; set; }
}
