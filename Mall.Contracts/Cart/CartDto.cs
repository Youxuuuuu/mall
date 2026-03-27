namespace Mall.Contracts.Cart;

public sealed record CartDto(
    Guid CartId,
    string UserId,
    IReadOnlyList<CartItemDto> Items,
    int TotalQuantity,
    decimal TotalAmount,
    DateTime UpdatedAtUtc);
