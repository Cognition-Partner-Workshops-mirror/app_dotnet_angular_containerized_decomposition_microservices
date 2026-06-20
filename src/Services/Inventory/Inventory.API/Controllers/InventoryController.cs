using Inventory.API.DTOs;
using Inventory.Domain.Entities;
using Inventory.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

/// <summary>
/// REST controller for inventory management operations.
/// Decomposed from the monolith's Product domain — owns stock-level tracking,
/// reorder thresholds, warehouse locations, and stock movement history.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IStockMovementRepository _stockMovementRepository;
    private readonly ILogger<InventoryController> _logger;

    public InventoryController(
        IInventoryRepository inventoryRepository,
        IStockMovementRepository stockMovementRepository,
        ILogger<InventoryController> logger)
    {
        _inventoryRepository = inventoryRepository;
        _stockMovementRepository = stockMovementRepository;
        _logger = logger;
    }

    /// <summary>
    /// Returns all inventory items.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<InventoryItemDto>>> GetAll()
    {
        var items = await _inventoryRepository.GetAllAsync();
        return Ok(items.Select(MapToDto));
    }

    /// <summary>
    /// Returns a single inventory item by its ID, including recent stock movements.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<InventoryItemDto>> GetById(int id)
    {
        var item = await _inventoryRepository.GetByIdAsync(id);
        if (item == null)
            return NotFound();

        return Ok(MapToDto(item));
    }

    /// <summary>
    /// Returns the inventory item linked to the given Product service product ID.
    /// </summary>
    [HttpGet("by-product/{productId:int}")]
    public async Task<ActionResult<InventoryItemDto>> GetByProductId(int productId)
    {
        var item = await _inventoryRepository.GetByProductIdAsync(productId);
        if (item == null)
            return NotFound();

        return Ok(MapToDto(item));
    }

    /// <summary>
    /// Returns items where stock is at or below the reorder level.
    /// </summary>
    [HttpGet("low-stock")]
    public async Task<ActionResult<IEnumerable<InventoryItemDto>>> GetLowStock()
    {
        var items = await _inventoryRepository.GetLowStockItemsAsync();
        return Ok(items.Select(MapToDto));
    }

    /// <summary>
    /// Creates a new inventory item — called when a product is added in the Product service.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<InventoryItemDto>> Create([FromBody] CreateInventoryItemDto dto)
    {
        // Ensure no duplicate for same ProductId
        var existing = await _inventoryRepository.GetByProductIdAsync(dto.ProductId);
        if (existing != null)
            return Conflict($"Inventory item already exists for ProductId {dto.ProductId}");

        var item = new InventoryItem
        {
            ProductId = dto.ProductId,
            Sku = dto.Sku,
            ProductName = dto.ProductName,
            QuantityOnHand = dto.QuantityOnHand,
            ReorderLevel = dto.ReorderLevel,
            ReorderQuantity = dto.ReorderQuantity,
            UnitCost = dto.UnitCost,
            WarehouseLocation = dto.WarehouseLocation,
            IsActive = true,
            IsDiscontinued = false
        };

        var created = await _inventoryRepository.AddAsync(item);
        _logger.LogInformation("Created inventory item {Id} for ProductId {ProductId}", created.Id, created.ProductId);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, MapToDto(created));
    }

    /// <summary>
    /// Updates metadata for an existing inventory item (not stock levels — use adjust-stock for that).
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateInventoryItemDto dto)
    {
        var item = await _inventoryRepository.GetByIdAsync(id);
        if (item == null)
            return NotFound();

        // Apply partial updates
        if (dto.ProductName != null) item.ProductName = dto.ProductName;
        if (dto.ReorderLevel.HasValue) item.ReorderLevel = dto.ReorderLevel.Value;
        if (dto.ReorderQuantity.HasValue) item.ReorderQuantity = dto.ReorderQuantity.Value;
        if (dto.UnitCost.HasValue) item.UnitCost = dto.UnitCost.Value;
        if (dto.WarehouseLocation != null) item.WarehouseLocation = dto.WarehouseLocation;
        if (dto.IsActive.HasValue) item.IsActive = dto.IsActive.Value;
        if (dto.IsDiscontinued.HasValue) item.IsDiscontinued = dto.IsDiscontinued.Value;

        await _inventoryRepository.UpdateAsync(item);
        _logger.LogInformation("Updated inventory item {Id}", id);

        return NoContent();
    }

    /// <summary>
    /// Records a stock adjustment and updates QuantityOnHand accordingly.
    /// </summary>
    [HttpPost("{id:int}/adjust-stock")]
    public async Task<ActionResult<StockMovementDto>> AdjustStock(int id, [FromBody] StockAdjustmentDto dto)
    {
        var item = await _inventoryRepository.GetByIdAsync(id);
        if (item == null)
            return NotFound();

        if (!Enum.TryParse<MovementType>(dto.MovementType, ignoreCase: true, out var movementType))
            return BadRequest($"Invalid MovementType. Valid values: {string.Join(", ", Enum.GetNames<MovementType>())}");

        // Determine signed quantity based on movement type
        var signedQty = movementType switch
        {
            MovementType.Receipt or MovementType.AdjustmentIn or MovementType.Return => dto.Quantity,
            MovementType.Issue or MovementType.AdjustmentOut or MovementType.Transfer => -dto.Quantity,
            _ => dto.Quantity
        };

        // Prevent negative stock
        if (item.QuantityOnHand + signedQty < 0)
            return BadRequest("Insufficient stock for this adjustment");

        item.QuantityOnHand += signedQty;
        await _inventoryRepository.UpdateAsync(item);

        var movement = new StockMovement
        {
            InventoryItemId = id,
            MovementType = movementType,
            Quantity = signedQty,
            Reason = dto.Reason,
            ReferenceNumber = dto.ReferenceNumber,
            MovementDate = DateTime.UtcNow
        };

        var created = await _stockMovementRepository.AddAsync(movement);
        _logger.LogInformation(
            "Stock adjustment: Item {Id}, Type {Type}, Qty {Qty}, New OnHand {OnHand}",
            id, movementType, signedQty, item.QuantityOnHand);

        return Ok(MapMovementToDto(created));
    }

    /// <summary>
    /// Returns the stock movement history for an inventory item.
    /// </summary>
    [HttpGet("{id:int}/movements")]
    public async Task<ActionResult<IEnumerable<StockMovementDto>>> GetMovements(int id)
    {
        var item = await _inventoryRepository.GetByIdAsync(id);
        if (item == null)
            return NotFound();

        var movements = await _stockMovementRepository.GetByInventoryItemIdAsync(id);
        return Ok(movements.Select(MapMovementToDto));
    }

    /// <summary>
    /// Deletes an inventory item and its movement history.
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _inventoryRepository.GetByIdAsync(id);
        if (item == null)
            return NotFound();

        await _inventoryRepository.DeleteAsync(id);
        _logger.LogInformation("Deleted inventory item {Id}", id);

        return NoContent();
    }

    // --- Mapping helpers ---

    private static InventoryItemDto MapToDto(InventoryItem item) => new()
    {
        Id = item.Id,
        ProductId = item.ProductId,
        Sku = item.Sku,
        ProductName = item.ProductName,
        QuantityOnHand = item.QuantityOnHand,
        ReorderLevel = item.ReorderLevel,
        ReorderQuantity = item.ReorderQuantity,
        UnitCost = item.UnitCost,
        WarehouseLocation = item.WarehouseLocation,
        IsActive = item.IsActive,
        IsDiscontinued = item.IsDiscontinued,
        CreatedDate = item.CreatedDate,
        UpdatedDate = item.UpdatedDate
    };

    private static StockMovementDto MapMovementToDto(StockMovement m) => new()
    {
        Id = m.Id,
        InventoryItemId = m.InventoryItemId,
        MovementType = m.MovementType.ToString(),
        Quantity = m.Quantity,
        Reason = m.Reason,
        ReferenceNumber = m.ReferenceNumber,
        MovementDate = m.MovementDate,
        PerformedBy = m.PerformedBy
    };
}
