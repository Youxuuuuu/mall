namespace Mall.Api.Infrastructure.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = "Mall.Api";
    public string Audience { get; init; } = "Mall.Client";
    public string Key { get; init; } = "MallSuperSecretDevelopmentKey12345";
    public int ExpirationMinutes { get; init; } = 120;
}
