using Buyer.Domain.Entities;
using Buyer.Domain.Interfaces;
using Buyer.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Buyer.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of the Buyer repository.
/// </summary>
public class BuyerRepository : IBuyerRepository
{
    private readonly BuyerDbContext _context;

    public BuyerRepository(BuyerDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<BuyerEntity>> GetAllAsync()
    {
        return await _context.Buyers
            .OrderBy(b => b.CompanyName)
            .ToListAsync();
    }

    public async Task<BuyerEntity?> GetByIdAsync(Guid id)
    {
        return await _context.Buyers.FindAsync(id);
    }

    public async Task<BuyerEntity?> GetByCompanyNameAsync(string companyName)
    {
        return await _context.Buyers
            .FirstOrDefaultAsync(b => b.CompanyName == companyName);
    }

    public async Task<BuyerEntity> CreateAsync(BuyerEntity buyer)
    {
        buyer.Id = Guid.NewGuid();
        buyer.CreatedAt = DateTime.UtcNow;
        _context.Buyers.Add(buyer);
        await _context.SaveChangesAsync();
        return buyer;
    }

    public async Task<BuyerEntity> UpdateAsync(BuyerEntity buyer)
    {
        buyer.UpdatedAt = DateTime.UtcNow;
        _context.Buyers.Update(buyer);
        await _context.SaveChangesAsync();
        return buyer;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var buyer = await _context.Buyers.FindAsync(id);
        if (buyer == null) return false;

        _context.Buyers.Remove(buyer);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ExistsAsync(Guid id)
    {
        return await _context.Buyers.AnyAsync(b => b.Id == id);
    }
}
