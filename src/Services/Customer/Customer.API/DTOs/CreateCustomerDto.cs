namespace Customer.API.DTOs;

/// <summary>
/// Request DTO for creating a new customer.
/// </summary>
public record CreateCustomerDto(
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? Address,
    string? City,
    string? State,
    string? ZipCode,
    string? Country,
    DateTime? DateOfBirth
);
