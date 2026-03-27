namespace Mall.Contracts.Cart;

public sealed record CartItemDto(
    Guid ProductId,
    string ProductName,
    string Category,
    string ImageUrl,
    decimal UnitPrice,
    int Quantity,
    int Stock,
    decimal LineTotal);
