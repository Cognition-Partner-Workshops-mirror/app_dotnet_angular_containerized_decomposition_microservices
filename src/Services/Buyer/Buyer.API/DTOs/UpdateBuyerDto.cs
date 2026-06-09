namespace Buyer.API.DTOs;

/// <summary>
/// Request DTO for updating an existing buyer.
/// </summary>
public record UpdateBuyerDto(
    string CompanyName,
    string ContactName,
    string ContactEmail,
    string? ContactPhone,
    string? BillingAddress,
    string? ShippingAddress,
    string? TaxId,
    string? PaymentTerms,
    decimal CreditLimit,
    bool IsActive
);
