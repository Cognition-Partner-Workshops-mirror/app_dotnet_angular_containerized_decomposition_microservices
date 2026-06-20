using Inventory.Domain.Entities;

namespace Inventory.Domain.Interfaces;

/// <summary>
/// Repository contract for inventory item persistence operations.
/// </summary>
public interface IInventoryRepository
{
    Task<IEnumerable<InventoryItem>> GetAllAsync();
    Task<InventoryItem?> GetByIdAsync(int id);
    Task<InventoryItem?> GetByProductIdAsync(int productId);
    Task<InventoryItem?> GetBySkuAsync(string sku);
    Task<IEnumerable<InventoryItem>> GetLowStockItemsAsync();
    Task<InventoryItem> AddAsync(InventoryItem item);
    Task UpdateAsync(InventoryItem item);
    Task DeleteAsync(int id);
}
