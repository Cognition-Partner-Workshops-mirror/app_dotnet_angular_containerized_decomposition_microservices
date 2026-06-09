namespace Customer.API.DTOs;

/// <summary>
/// Response DTO representing a customer record.
/// </summary>
public record CustomerResponseDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? Address,
    string? City,
    string? State,
    string? ZipCode,
    string? Country,
    DateTime? DateOfBirth,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);
