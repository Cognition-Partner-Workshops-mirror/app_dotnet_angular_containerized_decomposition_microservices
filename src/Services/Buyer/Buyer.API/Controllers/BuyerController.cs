using Buyer.API.DTOs;
using Buyer.Domain.Entities;
using Buyer.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Buyer.API.Controllers;

/// <summary>
/// REST API controller for managing buyer (B2B company) records.
/// Provides full CRUD operations for the Buyer microservice.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class BuyerController : ControllerBase
{
    private readonly IBuyerRepository _repository;
    private readonly ILogger<BuyerController> _logger;

    public BuyerController(IBuyerRepository repository, ILogger<BuyerController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Retrieves all buyers.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<BuyerResponseDto>>> GetAll()
    {
        _logger.LogInformation("Retrieving all buyers");
        var buyers = await _repository.GetAllAsync();

        var response = buyers.Select(MapToResponse);
        return Ok(response);
    }

    /// <summary>
    /// Retrieves a buyer by unique identifier.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BuyerResponseDto>> GetById(Guid id)
    {
        _logger.LogInformation("Retrieving buyer with ID: {BuyerId}", id);
        var buyer = await _repository.GetByIdAsync(id);

        if (buyer == null)
        {
            _logger.LogWarning("Buyer not found: {BuyerId}", id);
            return NotFound(new { message = $"Buyer with ID '{id}' not found." });
        }

        return Ok(MapToResponse(buyer));
    }

    /// <summary>
    /// Retrieves a buyer by company name.
    /// </summary>
    [HttpGet("by-company/{companyName}")]
    public async Task<ActionResult<BuyerResponseDto>> GetByCompanyName(string companyName)
    {
        _logger.LogInformation("Retrieving buyer by company name: {CompanyName}", companyName);
        var buyer = await _repository.GetByCompanyNameAsync(companyName);

        if (buyer == null)
        {
            return NotFound(new { message = $"Buyer with company name '{companyName}' not found." });
        }

        return Ok(MapToResponse(buyer));
    }

    /// <summary>
    /// Creates a new buyer record.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<BuyerResponseDto>> Create([FromBody] CreateBuyerDto dto)
    {
        _logger.LogInformation("Creating new buyer: {CompanyName}", dto.CompanyName);

        var entity = new BuyerEntity
        {
            CompanyName = dto.CompanyName,
            ContactName = dto.ContactName,
            ContactEmail = dto.ContactEmail,
            ContactPhone = dto.ContactPhone ?? string.Empty,
            BillingAddress = dto.BillingAddress ?? string.Empty,
            ShippingAddress = dto.ShippingAddress ?? string.Empty,
            TaxId = dto.TaxId ?? string.Empty,
            PaymentTerms = dto.PaymentTerms ?? string.Empty,
            CreditLimit = dto.CreditLimit
        };

        var created = await _repository.CreateAsync(entity);
        _logger.LogInformation("Buyer created with ID: {BuyerId}", created.Id);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, MapToResponse(created));
    }

    /// <summary>
    /// Updates an existing buyer record.
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BuyerResponseDto>> Update(Guid id, [FromBody] UpdateBuyerDto dto)
    {
        _logger.LogInformation("Updating buyer: {BuyerId}", id);

        var existing = await _repository.GetByIdAsync(id);
        if (existing == null)
        {
            return NotFound(new { message = $"Buyer with ID '{id}' not found." });
        }

        // Apply updates to existing entity
        existing.CompanyName = dto.CompanyName;
        existing.ContactName = dto.ContactName;
        existing.ContactEmail = dto.ContactEmail;
        existing.ContactPhone = dto.ContactPhone ?? string.Empty;
        existing.BillingAddress = dto.BillingAddress ?? string.Empty;
        existing.ShippingAddress = dto.ShippingAddress ?? string.Empty;
        existing.TaxId = dto.TaxId ?? string.Empty;
        existing.PaymentTerms = dto.PaymentTerms ?? string.Empty;
        existing.CreditLimit = dto.CreditLimit;
        existing.IsActive = dto.IsActive;

        var updated = await _repository.UpdateAsync(existing);
        return Ok(MapToResponse(updated));
    }

    /// <summary>
    /// Deletes a buyer by ID.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        _logger.LogInformation("Deleting buyer: {BuyerId}", id);

        var deleted = await _repository.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound(new { message = $"Buyer with ID '{id}' not found." });
        }

        return NoContent();
    }

    // Maps domain entity to response DTO
    private static BuyerResponseDto MapToResponse(BuyerEntity entity) =>
        new(
            entity.Id,
            entity.CompanyName,
            entity.ContactName,
            entity.ContactEmail,
            entity.ContactPhone,
            entity.BillingAddress,
            entity.ShippingAddress,
            entity.TaxId,
            entity.PaymentTerms,
            entity.CreditLimit,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt
        );
}
