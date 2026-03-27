namespace Mall.Contracts.Cart;

public sealed record UpdateCartItemQuantityRequest
{
    public int Quantity { get; set; }
}
