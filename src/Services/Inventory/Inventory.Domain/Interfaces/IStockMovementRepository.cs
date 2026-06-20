using Inventory.Domain.Entities;

namespace Inventory.Domain.Interfaces;

/// <summary>
/// Repository contract for stock movement persistence operations.
/// </summary>
public interface IStockMovementRepository
{
    Task<IEnumerable<StockMovement>> GetByInventoryItemIdAsync(int inventoryItemId);
    Task<StockMovement> AddAsync(StockMovement movement);
}
