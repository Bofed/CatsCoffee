namespace CatsCoffee.Dtos;

public record CreateOrderRequest(
    string FullName,
    string Phone,
    string? Email,
    string DeliveryType,
    string? Address,
    string? Comment
);