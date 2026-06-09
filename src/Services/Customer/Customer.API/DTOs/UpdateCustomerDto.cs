namespace Customer.API.DTOs;

/// <summary>
/// Request DTO for updating an existing customer.
/// </summary>
public record UpdateCustomerDto(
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
    bool IsActive
);
