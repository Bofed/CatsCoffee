namespace CatsCoffee.Dtos;

public record RegisterRequest(
    string? Login,
    string? Email,
    string? Password
); 

public record LoginRequest(string? Login, string? Password);
public record ProfileDto(
    string? Email,
    string? FirstName,
    string? LastName,
    DateTime? BirthDate,
    string? Address
); public record AddToCartRequest(string MenuItemKey, int Quantity);

public record ForgotPasswordRequest(string? Email);
public record ResetPasswordRequest(string? Email, string? Code, string? NewPassword);

public record UpdateOrderStatusRequest(string? Status);

public record UpdateBookingStatusRequest(string? Status);