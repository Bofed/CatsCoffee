namespace CatsCoffee.Dtos;

public record RegisterRequest(string? Login, string? Password);
public record LoginRequest(string? Login, string? Password);
public record ProfileDto(string? FirstName, string? LastName, DateTime? BirthDate, string? Address);
public record AddToCartRequest(string MenuItemKey, int Quantity);