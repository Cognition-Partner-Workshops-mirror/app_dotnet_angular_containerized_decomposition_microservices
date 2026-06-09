using Customer.API.DTOs;
using Customer.Domain.Entities;
using Customer.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Customer.API.Controllers;

/// <summary>
/// REST API controller for managing customer records.
/// Provides full CRUD operations for the Customer microservice.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CustomerController : ControllerBase
{
    private readonly ICustomerRepository _repository;
    private readonly ILogger<CustomerController> _logger;

    public CustomerController(ICustomerRepository repository, ILogger<CustomerController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Retrieves all customers.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CustomerResponseDto>>> GetAll()
    {
        _logger.LogInformation("Retrieving all customers");
        var customers = await _repository.GetAllAsync();

        var response = customers.Select(MapToResponse);
        return Ok(response);
    }

    /// <summary>
    /// Retrieves a customer by unique identifier.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerResponseDto>> GetById(Guid id)
    {
        _logger.LogInformation("Retrieving customer with ID: {CustomerId}", id);
        var customer = await _repository.GetByIdAsync(id);

        if (customer == null)
        {
            _logger.LogWarning("Customer not found: {CustomerId}", id);
            return NotFound(new { message = $"Customer with ID '{id}' not found." });
        }

        return Ok(MapToResponse(customer));
    }

    /// <summary>
    /// Retrieves a customer by email address.
    /// </summary>
    [HttpGet("by-email/{email}")]
    public async Task<ActionResult<CustomerResponseDto>> GetByEmail(string email)
    {
        _logger.LogInformation("Retrieving customer by email: {Email}", email);
        var customer = await _repository.GetByEmailAsync(email);

        if (customer == null)
        {
            return NotFound(new { message = $"Customer with email '{email}' not found." });
        }

        return Ok(MapToResponse(customer));
    }

    /// <summary>
    /// Creates a new customer record.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<CustomerResponseDto>> Create([FromBody] CreateCustomerDto dto)
    {
        _logger.LogInformation("Creating new customer with email: {Email}", dto.Email);

        var entity = new CustomerEntity
        {
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            Phone = dto.Phone ?? string.Empty,
            Address = dto.Address ?? string.Empty,
            City = dto.City ?? string.Empty,
            State = dto.State ?? string.Empty,
            ZipCode = dto.ZipCode ?? string.Empty,
            Country = dto.Country ?? string.Empty,
            DateOfBirth = dto.DateOfBirth
        };

        var created = await _repository.CreateAsync(entity);
        _logger.LogInformation("Customer created with ID: {CustomerId}", created.Id);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, MapToResponse(created));
    }

    /// <summary>
    /// Updates an existing customer record.
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CustomerResponseDto>> Update(Guid id, [FromBody] UpdateCustomerDto dto)
    {
        _logger.LogInformation("Updating customer: {CustomerId}", id);

        var existing = await _repository.GetByIdAsync(id);
        if (existing == null)
        {
            return NotFound(new { message = $"Customer with ID '{id}' not found." });
        }

        // Apply updates to existing entity
        existing.FirstName = dto.FirstName;
        existing.LastName = dto.LastName;
        existing.Email = dto.Email;
        existing.Phone = dto.Phone ?? string.Empty;
        existing.Address = dto.Address ?? string.Empty;
        existing.City = dto.City ?? string.Empty;
        existing.State = dto.State ?? string.Empty;
        existing.ZipCode = dto.ZipCode ?? string.Empty;
        existing.Country = dto.Country ?? string.Empty;
        existing.DateOfBirth = dto.DateOfBirth;
        existing.IsActive = dto.IsActive;

        var updated = await _repository.UpdateAsync(existing);
        return Ok(MapToResponse(updated));
    }

    /// <summary>
    /// Deletes a customer by ID.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        _logger.LogInformation("Deleting customer: {CustomerId}", id);

        var deleted = await _repository.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound(new { message = $"Customer with ID '{id}' not found." });
        }

        return NoContent();
    }

    // Maps domain entity to response DTO
    private static CustomerResponseDto MapToResponse(CustomerEntity entity) =>
        new(
            entity.Id,
            entity.FirstName,
            entity.LastName,
            entity.Email,
            entity.Phone,
            entity.Address,
            entity.City,
            entity.State,
            entity.ZipCode,
            entity.Country,
            entity.DateOfBirth,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt
        );
}
