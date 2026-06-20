using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Data;

/// <summary>
/// EF Core DbContext for the Inventory bounded context.
/// Owns its own database following the database-per-service pattern.
/// </summary>
public class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options)
    {
    }

    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // InventoryItem configuration
        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ProductId).IsUnique();
            entity.HasIndex(e => e.Sku).IsUnique();

            entity.Property(e => e.UnitCost).HasPrecision(18, 2);

            // One-to-many relationship with StockMovement
            entity.HasMany(e => e.StockMovements)
                  .WithOne(m => m.InventoryItem)
                  .HasForeignKey(m => m.InventoryItemId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // StockMovement configuration
        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.MovementDate);
        });

        // Seed initial inventory data migrated from monolith demo data
        SeedData(modelBuilder);
    }

    /// <summary>
    /// Seeds inventory data corresponding to the monolith's Product seed records.
    /// </summary>
    private static void SeedData(ModelBuilder modelBuilder)
    {
        var seedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        modelBuilder.Entity<InventoryItem>().HasData(
            new InventoryItem
            {
                Id = 1,
                ProductId = 1,
                Sku = "BMW-M6-001",
                ProductName = "BMW M6",
                QuantityOnHand = 12,
                ReorderLevel = 5,
                ReorderQuantity = 10,
                UnitCost = 109775m,
                WarehouseLocation = "A-01-01",
                IsActive = true,
                IsDiscontinued = false,
                CreatedDate = seedDate,
                UpdatedDate = seedDate,
                CreatedBy = "system"
            },
            new InventoryItem
            {
                Id = 2,
                ProductId = 2,
                Sku = "NIS-PAT-001",
                ProductName = "Nissan Patrol",
                QuantityOnHand = 4,
                ReorderLevel = 3,
                ReorderQuantity = 8,
                UnitCost = 78990m,
                WarehouseLocation = "A-01-02",
                IsActive = true,
                IsDiscontinued = false,
                CreatedDate = seedDate,
                UpdatedDate = seedDate,
                CreatedBy = "system"
            }
        );
    }
}
