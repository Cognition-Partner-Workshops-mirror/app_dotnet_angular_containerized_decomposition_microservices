namespace Buyer.API.DTOs;

/// <summary>
/// Response DTO representing a buyer record.
/// </summary>
public record BuyerResponseDto(
    Guid Id,
    string CompanyName,
    string ContactName,
    string ContactEmail,
    string? ContactPhone,
    string? BillingAddress,
    string? ShippingAddress,
    string? TaxId,
    string? PaymentTerms,
    decimal CreditLimit,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);
