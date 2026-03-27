namespace Mall.Api.Entities;

public sealed class Cart
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public AppUser? User { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public List<CartItem> Items { get; set; } = [];
}
