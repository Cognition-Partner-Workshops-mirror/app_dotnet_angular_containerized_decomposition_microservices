using System.ComponentModel.DataAnnotations;

namespace Inventory.API.DTOs;

/// <summary>
/// DTO for recording stock adjustments (receipts, issues, returns).
/// </summary>
public class StockAdjustmentDto
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be positive")]
    public int Quantity { get; set; }

    [Required]
    public string MovementType { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Reason { get; set; }

    [MaxLength(100)]
    public string? ReferenceNumber { get; set; }
}
