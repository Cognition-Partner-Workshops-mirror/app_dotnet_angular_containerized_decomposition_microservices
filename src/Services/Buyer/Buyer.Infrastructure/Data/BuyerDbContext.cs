using Buyer.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Buyer.Infrastructure.Data;

/// <summary>
/// EF Core database context for the Buyer microservice.
/// Uses database-per-service pattern with PostgreSQL.
/// </summary>
public class BuyerDbContext : DbContext
{
    public BuyerDbContext(DbContextOptions<BuyerDbContext> options) : base(options)
    {
    }

    public DbSet<BuyerEntity> Buyers => Set<BuyerEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Buyer entity mapping
        modelBuilder.Entity<BuyerEntity>(entity =>
        {
            entity.ToTable("buyers");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.Property(e => e.CompanyName).IsRequired().HasMaxLength(200);
            entity.HasIndex(e => e.CompanyName).IsUnique();
            entity.Property(e => e.ContactName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.ContactEmail).IsRequired().HasMaxLength(255);
            entity.HasIndex(e => e.ContactEmail).IsUnique();
            entity.Property(e => e.ContactPhone).HasMaxLength(20);
            entity.Property(e => e.BillingAddress).HasMaxLength(500);
            entity.Property(e => e.ShippingAddress).HasMaxLength(500);
            entity.Property(e => e.TaxId).HasMaxLength(50);
            entity.Property(e => e.PaymentTerms).HasMaxLength(100);
            entity.Property(e => e.CreditLimit).HasPrecision(18, 2);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");
        });
    }
}
