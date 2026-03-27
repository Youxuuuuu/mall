namespace Mall.Contracts.Cart;

public sealed record AddCartItemRequest
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; } = 1;
}
