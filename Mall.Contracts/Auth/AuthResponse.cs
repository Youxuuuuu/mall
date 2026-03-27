namespace Mall.Contracts.Auth;

public sealed record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    UserSummaryDto User);
