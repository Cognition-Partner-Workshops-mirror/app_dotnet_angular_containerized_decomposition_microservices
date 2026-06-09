using Customer.Domain.Entities;

namespace Customer.Domain.Interfaces;

/// <summary>
/// Repository interface for Customer aggregate root.
/// </summary>
public interface ICustomerRepository
{
    Task<IEnumerable<CustomerEntity>> GetAllAsync();
    Task<CustomerEntity?> GetByIdAsync(Guid id);
    Task<CustomerEntity?> GetByEmailAsync(string email);
    Task<CustomerEntity> CreateAsync(CustomerEntity customer);
    Task<CustomerEntity> UpdateAsync(CustomerEntity customer);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> ExistsAsync(Guid id);
}
