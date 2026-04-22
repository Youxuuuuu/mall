namespace Mall.Api.Entities;

public sealed class Favorite
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public AppUser? User { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}