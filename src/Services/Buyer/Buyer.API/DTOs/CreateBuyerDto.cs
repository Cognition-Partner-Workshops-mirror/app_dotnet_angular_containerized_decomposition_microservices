namespace Buyer.API.DTOs;

/// <summary>
/// Request DTO for creating a new buyer.
/// </summary>
public record CreateBuyerDto(
    string CompanyName,
    string ContactName,
    string ContactEmail,
    string? ContactPhone,
    string? BillingAddress,
    string? ShippingAddress,
    string? TaxId,
    string? PaymentTerms,
    decimal CreditLimit
);
