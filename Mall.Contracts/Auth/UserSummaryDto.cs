namespace Mall.Contracts.Auth;

public sealed record UserSummaryDto(
    string Id,
    string UserName,
    string Email);
