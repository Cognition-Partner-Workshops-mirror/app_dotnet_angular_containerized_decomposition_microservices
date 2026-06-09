using Buyer.Domain.Entities;

namespace Buyer.Domain.Interfaces;

/// <summary>
/// Repository interface for Buyer aggregate root.
/// </summary>
public interface IBuyerRepository
{
    Task<IEnumerable<BuyerEntity>> GetAllAsync();
    Task<BuyerEntity?> GetByIdAsync(Guid id);
    Task<BuyerEntity?> GetByCompanyNameAsync(string companyName);
    Task<BuyerEntity> CreateAsync(BuyerEntity buyer);
    Task<BuyerEntity> UpdateAsync(BuyerEntity buyer);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> ExistsAsync(Guid id);
}
