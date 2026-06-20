using Inventory.Domain.Entities;
using Inventory.Domain.Interfaces;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of the inventory item repository.
/// </summary>
public class InventoryRepository : IInventoryRepository
{
    private readonly InventoryDbContext _context;

    public InventoryRepository(InventoryDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<InventoryItem>> GetAllAsync()
    {
        return await _context.InventoryItems
            .AsNoTracking()
            .OrderBy(i => i.ProductName)
            .ToListAsync();
    }

    public async Task<InventoryItem?> GetByIdAsync(int id)
    {
        return await _context.InventoryItems
            .Include(i => i.StockMovements.OrderByDescending(m => m.MovementDate).Take(10))
            .FirstOrDefaultAsync(i => i.Id == id);
    }

    public async Task<InventoryItem?> GetByProductIdAsync(int productId)
    {
        return await _context.InventoryItems
            .FirstOrDefaultAsync(i => i.ProductId == productId);
    }

    public async Task<InventoryItem?> GetBySkuAsync(string sku)
    {
        return await _context.InventoryItems
            .FirstOrDefaultAsync(i => i.Sku == sku);
    }

    /// <summary>
    /// Returns items where QuantityOnHand is at or below the ReorderLevel.
    /// </summary>
    public async Task<IEnumerable<InventoryItem>> GetLowStockItemsAsync()
    {
        return await _context.InventoryItems
            .AsNoTracking()
            .Where(i => i.IsActive && !i.IsDiscontinued && i.QuantityOnHand <= i.ReorderLevel)
            .OrderBy(i => i.QuantityOnHand)
            .ToListAsync();
    }

    public async Task<InventoryItem> AddAsync(InventoryItem item)
    {
        _context.InventoryItems.Add(item);
        await _context.SaveChangesAsync();
        return item;
    }

    public async Task UpdateAsync(InventoryItem item)
    {
        item.UpdatedDate = DateTime.UtcNow;
        _context.InventoryItems.Update(item);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var item = await _context.InventoryItems.FindAsync(id);
        if (item != null)
        {
            _context.InventoryItems.Remove(item);
            await _context.SaveChangesAsync();
        }
    }
}
